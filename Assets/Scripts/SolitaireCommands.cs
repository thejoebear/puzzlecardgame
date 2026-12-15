using System.Collections.Generic;
using UnityEngine;

internal static class SolitaireMoveAccounting
{
    public static void RecordExecute(SolitaireManager manager, out bool countedMove, out bool nebulaWasActive, out int nebulaMovesBefore)
    {
        // Gravity (and similar) auto-moves must not burn Nebula charges or inflate star move count
        if (AbilitySystem.Instance != null && AbilitySystem.Instance.suppressMoveAccounting)
        {
            countedMove = false;
            nebulaWasActive = false;
            nebulaMovesBefore = 0;
            return;
        }

        nebulaWasActive = AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive;
        nebulaMovesBefore = AbilitySystem.Instance != null ? AbilitySystem.Instance.nebulaMovesRemaining : 0;
        countedMove = !nebulaWasActive;

        if (countedMove)
            manager.moveCount++;

        manager.MarkPlayerInteraction();
        manager.UpdateMoveCountText();
        if (AbilitySystem.Instance != null)
            AbilitySystem.Instance.OnMoveMade();
        if (countedMove)
            FirstSessionHook.Instance?.NotifyMoveMade(manager);
    }

    public static void RecordUndo(SolitaireManager manager, bool countedMove, bool nebulaWasActive, int nebulaMovesBefore)
    {
        if (countedMove)
            manager.moveCount = Mathf.Max(0, manager.moveCount - 1);

        if (AbilitySystem.Instance != null)
            AbilitySystem.Instance.OnMoveUndone(nebulaWasActive, nebulaMovesBefore);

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
    private List<CardData> pileCardsSnapshot;
    private bool executed;
    public bool WasExecuted => executed;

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
        if (cards == null || cards.Count == 0 || manager == null || sourcePile == null || targetPile == null)
            return;

        List<CardData> targetList = manager.GetPileList(targetPile.type, targetPile.index);
        List<CardData> sourceList = manager.GetPileList(sourcePile.type, sourcePile.index);
        if (targetList == null || sourceList == null)
        {
            Debug.LogError("[MoveCardCommand] Invalid pile index; move aborted.");
            return;
        }

        executed = true;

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
            targetList.Add(card);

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
            sourceList.Remove(card);
        }

        manager.RefreshPileVisuals(sourcePile.type, sourcePile.index);
        if (targetPile.type == PileType.Foundation)
            manager.RefreshPileVisuals(targetPile.type, targetPile.index);

        if (sourcePile.type == PileType.Foundation && sourceList.Count == 0)
        {
            manager.foundationCategories[sourcePile.index] = null;
        }

        int countBefore = manager.completedCardsCount;
        pileCardsSnapshot = new List<CardData>(targetList);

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

        SolitaireMoveAccounting.RecordExecute(manager, out countedMove, out nebulaWasActive, out nebulaMovesBefore);
        manager.WarnNearCapacityColumns();
    }

    public void Undo()
    {
        // Skip no-op executes that were still pushed onto history
        if (!executed) return;

        List<CardData> targetList = manager.GetPileList(targetPile.type, targetPile.index);
        List<CardData> sourceList = manager.GetPileList(sourcePile.type, sourcePile.index);
        if (targetList == null || sourceList == null) return;

        if (pileCardsSnapshot != null)
        {
            targetList.AddRange(pileCardsSnapshot);
            foreach (var cData in pileCardsSnapshot)
            {
                CardDisplay cd = manager.FindCardDisplay(cData);
                if (cd != null)
                {
                    // Cancel in-flight cleanup tweens so their hide callbacks cannot fire after restore
                    CardMotion motion = cd.GetComponent<CardMotion>();
                    if (motion != null) motion.Cancel();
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
            targetList.Remove(card);
            sourceList.Add(card);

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

        SolitaireMoveAccounting.RecordUndo(manager, countedMove, nebulaWasActive, nebulaMovesBefore);
    }

    private bool[] SnapshotFoundationLocks()
    {
        if (manager.foundationPiles == null) return null;

        bool[] locks = new bool[manager.foundationPiles.Length];
        for (int i = 0; i < manager.foundationPiles.Length; i++)
        {
            if (manager.foundationPiles[i] == null)
            {
                locks[i] = false;
                continue;
            }
            Pile pile = manager.foundationPiles[i].GetComponent<Pile>();
            locks[i] = pile != null && pile.isLocked;
        }
        return locks;
    }

    private void RestoreFoundationLocks()
    {
        if (prevFoundationLocked == null || manager.foundationPiles == null) return;

        for (int i = 0; i < prevFoundationLocked.Length && i < manager.foundationPiles.Length; i++)
        {
            if (manager.foundationPiles[i] == null) continue;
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
    private bool executed;
    public bool WasExecuted => executed;

    public DrawStockCommand(SolitaireManager manager, CardData card)
    {
        this.manager = manager;
        this.card = card;
    }

    public void Execute()
    {
        GameObject cardObj = manager.FindCardDisplay(card)?.gameObject;
        if (cardObj == null)
        {
            if (CardPool.Instance != null)
                cardObj = CardPool.Instance.GetCard(manager.wastePile);
            else if (manager.cardPrefab != null)
                cardObj = Object.Instantiate(manager.cardPrefab, manager.wastePile);

            if (cardObj == null)
            {
                Debug.LogError("[DrawStockCommand] Could not create card visual; draw aborted.");
                return;
            }
            cardObj.GetComponent<CardDisplay>()?.SetCard(card);
        }

        CardDisplay display = cardObj.GetComponent<CardDisplay>();
        if (display == null)
        {
            Debug.LogError("[DrawStockCommand] Card visual missing CardDisplay; draw aborted.");
            return;
        }

        // Mutate lists only after a visual exists so a failed spawn cannot desync data
        manager.stock.Remove(card);
        manager.waste.Add(card);
        executed = true;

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

        // Drawing under Nebula should not burn free moves (looking at stock ≠ a placement)
        if (AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive)
        {
            countedMove = false;
            nebulaWasActive = false;
            nebulaMovesBefore = 0;
        }
        else
        {
            SolitaireMoveAccounting.RecordExecute(manager, out countedMove, out nebulaWasActive, out nebulaMovesBefore);
        }
        FirstSessionHook.Instance?.NotifyStockDrawn();
    }

    public void Undo()
    {
        if (!executed) return;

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
        SolitaireMoveAccounting.RecordUndo(manager, countedMove, nebulaWasActive, nebulaMovesBefore);
    }
}

public class ResetStockCommand : ISolitaireCommand
{
    private SolitaireManager manager;
    private List<CardData> wasteSnapshot;
    private List<CardData> stockSnapshot;
    private bool executed;
    public bool WasExecuted => executed;

    public ResetStockCommand(SolitaireManager manager)
    {
        this.manager = manager;
        this.wasteSnapshot = manager.waste != null ? new List<CardData>(manager.waste) : new List<CardData>();
        this.stockSnapshot = manager.stock != null ? new List<CardData>(manager.stock) : new List<CardData>();
    }

    public void Execute()
    {
        if (manager.stock == null || manager.waste == null) return;

        manager.stock.AddRange(manager.waste);
        manager.waste.Clear();
        executed = true;

        // Recycle is not a board move — do not burn Nebula charges or inflate star move count
        FirstSessionHook.Instance?.NotifyStockRecycled();
    }

    public void Undo()
    {
        if (!executed) return;

        manager.CancelStockReset();

        manager.stock.Clear();
        manager.stock.AddRange(stockSnapshot);
        manager.waste.Clear();
        manager.waste.AddRange(wasteSnapshot);

        manager.RebuildWasteVisuals(wasteSnapshot);
    }
}
