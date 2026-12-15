using System.Collections.Generic;
using UnityEngine;

internal static class SolitaireMoveAccounting
{
    /// <param name="consumesNebula">
    /// True for card reorganizations that use Nebula's category bend.
    /// Stock draw / recycle never consume the Nebula window — they aren't free-stack moves.
    /// </param>
    public static void RecordExecute(
        SolitaireManager manager,
        out bool countedMove,
        out bool nebulaWasActive,
        out int nebulaMovesBefore,
        out bool burnedNebula,
        bool consumesNebula = true)
    {
        nebulaWasActive = AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive;
        nebulaMovesBefore = AbilitySystem.Instance != null ? AbilitySystem.Instance.nebulaMovesRemaining : 0;

        bool nebulaSuppressed = AbilitySystem.Instance != null && AbilitySystem.Instance.suppressNebulaConsume;
        burnedNebula = consumesNebula && !nebulaSuppressed;

        // Nebula free-move window: player reorgs and Pull auto-sorts skip the star counter.
        // Stock/recycle still count, and never burn the window.
        countedMove = !(nebulaWasActive && (burnedNebula || nebulaSuppressed));

        if (countedMove)
            manager.moveCount++;

        manager.MarkPlayerInteraction();
        manager.UpdateMoveCountText();
        if (AbilitySystem.Instance != null)
        {
            if (burnedNebula)
                AbilitySystem.Instance.OnMoveMade();
            else
                AbilitySystem.Instance.RefreshAffordance();
        }
        if (countedMove)
            FirstSessionHook.Instance?.NotifyMoveMade(manager);
    }

    public static void RecordUndo(
        SolitaireManager manager,
        bool countedMove,
        bool nebulaWasActive,
        int nebulaMovesBefore,
        bool burnedNebula)
    {
        if (countedMove)
            manager.moveCount = Mathf.Max(0, manager.moveCount - 1);

        if (AbilitySystem.Instance != null)
        {
            if (burnedNebula)
                AbilitySystem.Instance.OnMoveUndone(nebulaWasActive, nebulaMovesBefore);
            else
                AbilitySystem.Instance.RefreshAffordance();
        }

        manager.UpdateMoveCountText();
    }
}

public class MoveCardCommand : ISolitaireCommand
{
    private SolitaireManager manager;
    private List<CardData> cards;
    private Pile sourcePile;
    private Pile targetPile;
    private bool revealedCard;
    private CardData revealedCardData;
    private bool revealedMystery;
    private CardData revealedMysteryData;
    private CardCategory? prevTargetFoundationCategory;
    private CardCategory? prevSourceFoundationCategory;
    private int prevCompletedCount;
    private bool[] prevFoundationLocked;
    private bool offset;
    private bool countedMove;
    private bool nebulaWasActive;
    private int nebulaMovesBefore;
    private bool burnedNebula;
    private List<CardData> pileCardsSnapshot;

    public MoveCardCommand(SolitaireManager manager, List<CardData> cards, Pile source, Pile target, bool offset = false)
    {
        this.manager = manager;
        this.cards = new List<CardData>(cards);
        this.sourcePile = source;
        this.targetPile = target;
        this.offset = offset;
    }

    public void Execute()
    {
        prevTargetFoundationCategory = targetPile.type == PileType.Foundation
            ? manager.foundationCategories[targetPile.index]
            : null;
        prevSourceFoundationCategory = sourcePile.type == PileType.Foundation
            ? manager.foundationCategories[sourcePile.index]
            : null;
        prevCompletedCount = manager.completedCardsCount;
        prevFoundationLocked = SnapshotFoundationLocks();

        float spacing = 30f;
        bool parkedOnEmptyColumn = false;
        if (targetPile.type == PileType.Tableau)
        {
            int beforeCount = manager.GetPileList(targetPile.type, targetPile.index).Count;
            parkedOnEmptyColumn = beforeCount == 0;
            int finalCount = beforeCount + cards.Count;
            float height = manager.tableausContainer != null ? manager.tableausContainer.rect.height : 800f;
            spacing = manager.GetVerticalSpacing(finalCount, height);
        }

        foreach (var card in cards)
        {
            manager.GetPileList(targetPile.type, targetPile.index).Add(card);

            CardDisplay display = manager.FindCardDisplay(card);
            if (display != null)
            {
                display.transform.SetParent(targetPile.transform, true);

                Vector3 targetLocalPos = Vector3.zero;
                int pileCount = manager.GetPileList(targetPile.type, targetPile.index).Count;
                if (offset)
                    targetLocalPos = new Vector3(0, -(pileCount - 1) * spacing, 0);
                else if (targetPile.type == PileType.Foundation)
                {
                    float depth = Mathf.Min(pileCount - 1, 8) * 5.6f;
                    targetLocalPos = new Vector3(depth * 0.5f, depth * 0.42f, 0f);
                }

                CardMotion motion = display.GetComponent<CardMotion>();
                if (motion == null) motion = display.gameObject.AddComponent<CardMotion>();

                bool toFoundation = targetPile.type == PileType.Foundation;
                motion.MoveTo(targetLocalPos, toFoundation ? 0.055f : 0.095f, () =>
                {
                    if (display != null)
                    {
                        display.transform.SetParent(targetPile.transform, true);
                        display.transform.localPosition = targetLocalPos;
                        // Land juice: foundation snaps feel punchier than tableau parks
                        display.GetComponent<CardMotion>()?.PopSnap(toFoundation ? 1.0f : 0.5f);
                        if (toFoundation) MobileHaptics.Light();
                    }
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayCardSnap();
                }, Quaternion.identity, Vector3.one);
            }
            else
            {
                ShipLog.Warn($"[MoveCardCommand] Card visual for {card.category} {card.rank} not found. List updated, but card is visually missing.");
            }
        }

        foreach (var card in cards)
        {
            manager.GetPileList(sourcePile.type, sourcePile.index).Remove(card);
        }

        manager.RefreshPileVisuals(sourcePile.type, sourcePile.index);
        if (targetPile.type == PileType.Foundation)
            manager.RefreshPileVisuals(targetPile.type, targetPile.index);

        if (sourcePile.type == PileType.Foundation && manager.GetPileList(sourcePile.type, sourcePile.index).Count == 0)
        {
            manager.foundationCategories[sourcePile.index] = null;
        }

        int countBefore = manager.completedCardsCount;
        pileCardsSnapshot = new List<CardData>(manager.GetPileList(targetPile.type, targetPile.index));

        if (targetPile.type == PileType.Foundation)
        {
            bool openedSlot = manager.foundationCategories[targetPile.index] == null;
            if (openedSlot)
            {
                manager.foundationCategories[targetPile.index] = cards[0].category;
                FirstSessionHook.Instance?.NotifyFoundationStarted();
            }

            if (JuiceManager.Instance != null)
            {
                JuiceManager.Instance.PulseBloom(2.35f, 0.34f);
                JuiceManager.Instance.FlashColor(Color.white, 0.36f);
            }
            if (CelestialJuiceManager.Instance != null)
                CelestialJuiceManager.Instance.PulseBloom(1.45f, 0.3f);

            // Brief gold flash on the foundation slot so the goal feels tangible
            targetPile.SetHighlight(true, new Color(1f, 0.88f, 0.38f, 0.72f));
            manager.FlashPileHighlight(targetPile, 0.8f);

            CardCategory? cat = manager.foundationCategories[targetPile.index];
            // One-away punch wins over open-slot toast when a 2-card category opens
            if (cat.HasValue
                && manager.activeCategorySizes != null
                && manager.activeCategorySizes.TryGetValue(cat.Value, out int need))
            {
                int have = manager.foundations[targetPile.index].Count;
                if (have == need - 1)
                {
                    CardDisplay top = manager.FindCardDisplay(cards[cards.Count - 1]);
                    top?.GetComponent<CardMotion>()?.PopSnap(1.0f);
                    PlayFeedbackToast.Ensure()?.Show("One more to clear!", 1.45f);
                }
                else if (openedSlot)
                {
                    PlayFeedbackToast.Ensure()?.Show($"Foundation: {cat.Value}", 1.2f);
                }
            }
        }

        manager.CheckAllCompletions();

        bool completed = manager.completedCardsCount > countBefore;
        if (!completed) pileCardsSnapshot = null;

        if (sourcePile.type == PileType.Tableau && sourcePile.transform.childCount > 0)
        {
            Transform lastChild = sourcePile.transform.GetChild(sourcePile.transform.childCount - 1);
            CardDisplay nextDisplay = lastChild.GetComponent<CardDisplay>();
            if (nextDisplay != null)
            {
                if (!nextDisplay.IsFaceUp)
                {
                    revealedCard = true;
                    revealedCardData = nextDisplay.cardData;
                    nextDisplay.Flip(true, animate: true);
                    if (lastChild.GetComponent<CardDraggable>() == null)
                        lastChild.gameObject.AddComponent<CardDraggable>();
                    FirstSessionHook.Instance?.NotifyTableauCardRevealed();
                }

                if (nextDisplay.IsMystery)
                {
                    revealedMystery = true;
                    revealedMysteryData = nextDisplay.cardData;
                    nextDisplay.RevealMystery();
                }
            }
        }

        if (parkedOnEmptyColumn)
            FirstSessionHook.Instance?.NotifyEmptyColumnPark();

        SolitaireMoveAccounting.RecordExecute(manager, out countedMove, out nebulaWasActive, out nebulaMovesBefore, out burnedNebula);
        manager.WarnNearCapacityColumns();
    }

    public void Undo()
    {
        if (pileCardsSnapshot != null)
        {
            manager.GetPileList(targetPile.type, targetPile.index).AddRange(pileCardsSnapshot);
            foreach (var cData in pileCardsSnapshot)
            {
                CardDisplay cd = manager.FindCardDisplay(cData);
                if (cd != null)
                {
                    cd.gameObject.SetActive(true);
                    cd.transform.SetParent(targetPile.transform, true);
                }
            }
        }

        if (revealedMystery && revealedMysteryData != null)
        {
            CardDisplay mysteryDisplay = manager.FindCardDisplay(revealedMysteryData);
            if (mysteryDisplay != null)
                mysteryDisplay.SetMystery(true);
        }

        if (revealedCard && revealedCardData != null)
        {
            CardDisplay revDisplay = manager.FindCardDisplay(revealedCardData);
            if (revDisplay != null)
            {
                revDisplay.Flip(false);
                CardDraggable drag = revDisplay.GetComponent<CardDraggable>();
                if (drag != null)
                    Object.Destroy(drag);
            }
        }

        for (int i = 0; i < cards.Count; i++)
        {
            CardData card = cards[i];
            CardDisplay display = manager.FindCardDisplay(card);
            manager.GetPileList(targetPile.type, targetPile.index).Remove(card);
            manager.GetPileList(sourcePile.type, sourcePile.index).Add(card);

            if (display != null)
                display.transform.SetParent(sourcePile.transform, true);
        }

        manager.RefreshPileVisuals(sourcePile.type, sourcePile.index);
        manager.RefreshPileVisuals(targetPile.type, targetPile.index);

        // Soft rewind cue so Undo feels intentional, not a teleport
        if (cards.Count > 0)
        {
            CardDisplay rewind = manager.FindCardDisplay(cards[cards.Count - 1]);
            rewind?.GetComponent<CardMotion>()?.PopSnap(0.22f);
        }

        if (targetPile.type == PileType.Foundation)
            manager.foundationCategories[targetPile.index] = prevTargetFoundationCategory;

        if (sourcePile.type == PileType.Foundation)
            manager.foundationCategories[sourcePile.index] = prevSourceFoundationCategory;

        manager.completedCardsCount = prevCompletedCount;
        RestoreFoundationLocks();

        SolitaireMoveAccounting.RecordUndo(manager, countedMove, nebulaWasActive, nebulaMovesBefore, burnedNebula);
    }

    private bool[] SnapshotFoundationLocks()
    {
        bool[] locks = new bool[manager.foundationPiles.Length];
        for (int i = 0; i < manager.foundationPiles.Length; i++)
        {
            Pile pile = manager.foundationPiles[i].GetComponent<Pile>();
            locks[i] = pile != null && pile.isLocked;
        }
        return locks;
    }

    private void RestoreFoundationLocks()
    {
        if (prevFoundationLocked == null) return;

        for (int i = 0; i < prevFoundationLocked.Length && i < manager.foundationPiles.Length; i++)
        {
            Pile pile = manager.foundationPiles[i].GetComponent<Pile>();
            if (pile != null)
                pile.SetLocked(prevFoundationLocked[i]);
        }
    }
}

public class DrawStockCommand : ISolitaireCommand
{
    private SolitaireManager manager;
    private CardData card;
    private bool countedMove;
    private bool nebulaWasActive;
    private int nebulaMovesBefore;
    private bool burnedNebula;

    public DrawStockCommand(SolitaireManager manager, CardData card)
    {
        this.manager = manager;
        this.card = card;
    }

    public void Execute()
    {
        manager.stock.Remove(card);
        manager.waste.Add(card);

        GameObject cardObj = manager.FindCardDisplay(card)?.gameObject;
        if (cardObj == null)
        {
            if (CardPool.Instance != null)
                cardObj = CardPool.Instance.GetCard(manager.wastePile);
            else
                cardObj = Object.Instantiate(manager.cardPrefab, manager.wastePile);

            cardObj.GetComponent<CardDisplay>().SetCard(card);
        }

        CardDisplay display = cardObj.GetComponent<CardDisplay>();
        if (display == null)
        {
            Debug.LogError("[DrawStockCommand] Card visual missing CardDisplay; draw aborted.");
            return;
        }

        cardObj.transform.SetParent(manager.wastePile, true);
        display.Flip(true, animate: true);

        VisualTheme theme = manager.currentLevelTheme;
        if (theme == null && manager.activeLevel != null)
            theme = manager.activeLevel.theme;
        display.ApplyTheme(theme);

        manager.RefreshPileVisuals(PileType.Waste, 0);

        CardMotion motion = cardObj.GetComponent<CardMotion>();
        if (motion != null)
        {
            Vector3 targetPos = cardObj.transform.localPosition;
            cardObj.transform.localPosition = Vector3.zero;
            motion.MoveTo(targetPos, 0.14f, () =>
            {
                // Draw should feel like a fresh opportunity, not a dead flick
                motion.PopSnap(0.32f);
            }, Quaternion.identity, Vector3.one);
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PlayCardFlick();
        if (cardObj.GetComponent<CardDraggable>() == null)
            cardObj.AddComponent<CardDraggable>();

        if (manager.stock.Count == 0)
            PlayFeedbackToast.Ensure()?.Show("Stock empty — recycle when ready", 1.4f);
        else if (manager.stock.Count == 1)
            PlayFeedbackToast.Ensure()?.Show("Last card in stock", 1.25f);
        else if (manager.stock.Count == 3)
            PlayFeedbackToast.Ensure()?.Show("Stock running low", 1.1f);

        // Soft telegraph: if the drawn card can foundation, gold-flash the slot
        manager.FlashFoundationOpportunity(card);


        // Stock draws never burn Nebula's free-stack window — but they still cost a star-move.
        SolitaireMoveAccounting.RecordExecute(manager, out countedMove, out nebulaWasActive, out nebulaMovesBefore, out burnedNebula, consumesNebula: false);
        if (nebulaWasActive
            && ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.NebulaStockSafe))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.NebulaStockSafe);
            PlayFeedbackToast.Ensure()?.Show(
                "Stock keeps the Nebula window — but still costs a star-move", 2.2f);
        }
        FirstSessionHook.Instance?.NotifyStockDrawn();
    }

    public void Undo()
    {
        manager.waste.Remove(card);
        manager.stock.Insert(0, card);

        CardDisplay display = manager.FindCardDisplay(card);
        if (display != null)
        {
            display.transform.SetParent(manager.stockPile, true);
            display.Flip(false);
            CardDraggable drag = display.GetComponent<CardDraggable>();
            if (drag != null)
                Object.Destroy(drag);
            display.transform.localPosition = Vector3.zero;
        }

        manager.RefreshPileVisuals(PileType.Waste, 0);
        SolitaireMoveAccounting.RecordUndo(manager, countedMove, nebulaWasActive, nebulaMovesBefore, burnedNebula);
    }
}

public class ResetStockCommand : ISolitaireCommand
{
    private SolitaireManager manager;
    private List<CardData> wasteSnapshot;
    private List<CardData> stockSnapshot;
    private bool countedMove;
    private bool nebulaWasActive;
    private int nebulaMovesBefore;
    private bool burnedNebula;

    public ResetStockCommand(SolitaireManager manager)
    {
        this.manager = manager;
        this.wasteSnapshot = new List<CardData>(manager.waste);
        this.stockSnapshot = new List<CardData>(manager.stock);
    }

    public void Execute()
    {
        manager.stock.AddRange(manager.waste);
        manager.waste.Clear();

        // Recycle is not a Nebula reorganization — keep the free-stack window intact.
        SolitaireMoveAccounting.RecordExecute(manager, out countedMove, out nebulaWasActive, out nebulaMovesBefore, out burnedNebula, consumesNebula: false);
        if (nebulaWasActive
            && ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.NebulaRecycleMove))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.NebulaRecycleMove);
            PlayFeedbackToast.Ensure()?.Show(
                "Recycle keeps the Nebula window — but still costs a star-move", 2.2f);
        }
        FirstSessionHook.Instance?.NotifyStockRecycled();
    }

    public void Undo()
    {
        manager.CancelStockReset();

        manager.stock.Clear();
        manager.stock.AddRange(stockSnapshot);
        manager.waste.Clear();
        manager.waste.AddRange(wasteSnapshot);

        manager.RebuildWasteVisuals(wasteSnapshot);
        SolitaireMoveAccounting.RecordUndo(manager, countedMove, nebulaWasActive, nebulaMovesBefore, burnedNebula);
    }
}
