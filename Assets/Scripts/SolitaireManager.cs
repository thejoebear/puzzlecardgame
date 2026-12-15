using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SolitaireManager : MonoBehaviour
{
public Deck deck;
    public GameObject cardPrefab;

    [Header("Piles")]
    public Transform stockPile;
    public Transform wastePile;
    public Transform[] foundationPiles; // 4
    public Transform[] tableauPiles;    // 7

    [Header("UI")]
    public GameObject victoryPanel;
    public GameObject gameOverPanel;

    [Header("Level Configuration")]
    public SolitaireLevelManager levelManager;

    [Header("Layout Containers")]
    public RectTransform headerBar;
    public RectTransform topPilesContainer;
    public RectTransform tableausContainer;
    public TMPro.TextMeshProUGUI moveCountText;
    public TMPro.TextMeshProUGUI totalCardsText;
    public StarProgressBar starProgressBar;

    [Header("Dynamic Spacing")]
    public float baseCardSpacing = 136f;
    public float minCardSpacing = 24f;
    public float bottomPadding = 20f;
    public float wasteFanSpacing = 168f;
    [Tooltip("Extra bottom pad in portrait so long stacks clear the home indicator.")]
    public float portraitBottomPadding = 24f;

    public Transform completedPile;

    [Header("Effects")]
    public ParticleSystem winParticles;
    public ParticleSystem categoryParticles;

    public List<CardData> currentDeckPool = new List<CardData>();
    public Dictionary<CardCategory, int> activeCategorySizes = new Dictionary<CardCategory, int>();
    public CardCategory?[] foundationCategories = new CardCategory?[4]; 
    public int totalCardsInCurrentGame = 0;
    public int completedCardsCount = 0;
    public int moveCount = 0;
    /// <summary>Categories already paid mid-hand coin drip this deal (survives undo so clears can't be farmed).</summary>
    internal HashSet<CardCategory> rewardedCategoryClears = new HashSet<CardCategory>();

    public List<CardData> stock = new List<CardData>();
    public List<CardData> waste = new List<CardData>();
    public List<CardData>[] foundations; 
    public List<CardData>[] tableaus = new List<CardData>[7];
    internal LevelData activeLevel;
    internal VisualTheme currentLevelTheme;
    internal int activeTableauCapacity = 0;
    internal bool activeUseMysteryCards = false;
    internal float activeMysteryChance = 0f;
    internal int activeLockedSlots = 0;

    public SolitaireHistory solitaireHistory = new SolitaireHistory();
    private bool isResetting = false;
    private Coroutine resetStockCoroutine;
    private CardData lastMovedCard;
    private Vector2Int lastLayoutScreen;
    private int lastLayoutOrient;

    private ISolitaireState currentState;

    void Awake()
    {
        levelManager = GetComponent<SolitaireLevelManager>();
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        VictoryPanelController.StopWinParticles(this);
        lastLayoutScreen = new Vector2Int(Screen.width, Screen.height);
        lastLayoutOrient = Screen.width >= Screen.height ? 1 : -1;
    }

    void Update()
    {
        if (currentState != null)
        {
            currentState.Update();
        }

        // Reflow stack spacing when rotating / multitasking changes the playfield.
        int orient = Screen.width >= Screen.height ? 1 : -1;
        if (orient != lastLayoutOrient
            || Mathf.Abs(Screen.width - lastLayoutScreen.x) > 16
            || Mathf.Abs(Screen.height - lastLayoutScreen.y) > 16)
        {
            lastLayoutOrient = orient;
            lastLayoutScreen = new Vector2Int(Screen.width, Screen.height);
            RefreshAllPileLayouts();
        }
    }

    public void RefreshAllPileLayouts()
    {
        if (tableauPiles != null)
        {
            for (int i = 0; i < tableauPiles.Length; i++)
                RefreshPileVisuals(PileType.Tableau, i);
        }
        RefreshPileVisuals(PileType.Waste, 0);
        if (foundationPiles != null)
        {
            for (int i = 0; i < foundationPiles.Length; i++)
                RefreshPileVisuals(PileType.Foundation, i);
        }
    }

    public void ChangeState(ISolitaireState newState)
    {
        if (currentState != null)
        {
            currentState.Exit();
        }

        currentState = newState;

        if (currentState != null)
        {
            currentState.Enter();
        }
    }

    /// <summary>Play input only — blocked during deal/win/lose and stock recycle animations.</summary>
    public bool IsPlayInputAllowed => currentState is SolitairePlayState && !isResetting;

    public bool IsInWinState => currentState is SolitaireWinState;

    public void InitializeGame(LevelData customLevel = null)
    {
        // Fresh deal: leave celebration overlays and win FX so Restart/Next feel clean
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        VictoryPanelController.StopWinParticles(this);
        // Reset star-band tracker so HUD doesn't inherit the previous deal's drop state
        lastStarCount = CelebrationCopy.MaxStars;

        ChangeState(new SolitaireInitState(this, customLevel));
    }

    internal IEnumerator InternalDealRoutine()
    {
        FeelFeedback.Ensure()?.BeginDealSequence();
        for (int i = 0; i < 7; i++)
        {
            float spacing = GetVerticalSpacing(tableaus[i].Count, tableausContainer.rect.height);
            for (int j = 0; j < tableaus[i].Count; j++)
            {
                CardData card = tableaus[i][j];
// Use Pool instead of Instantiate
                GameObject cardObj;
                if (CardPool.Instance != null)
                {
                    cardObj = CardPool.Instance.GetCard(stockPile);
                }
                else
                {
                    cardObj = Instantiate(cardPrefab, stockPile);
                }

                cardObj.transform.localPosition = Vector3.zero;
cardObj.transform.localScale = Vector3.zero; // Start small
                cardObj.transform.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(-20f, 20f));

                CardDisplay display = cardObj.GetComponent<CardDisplay>();
                display.SetCard(card);
                bool faceUp = (j == tableaus[i].Count - 1);
                display.Flip(faceUp);
                display.ApplyTheme(currentLevelTheme);

                if (faceUp && activeUseMysteryCards && UnityEngine.Random.value < activeMysteryChance && card.rank != 1)
                {
                    display.SetMystery(true);
                }
                
                // Reparent to Tableau but keep visual position
                cardObj.transform.SetParent(tableauPiles[i], true);
                Vector3 targetLocalPos = new Vector3(0, -j * spacing, 0);
                
                CardMotion motion = cardObj.GetComponent<CardMotion>();
if (motion == null) motion = cardObj.AddComponent<CardMotion>();
                
                // Glide to position with scale-up and rotation reset
                int levelIdx = levelManager != null ? levelManager.currentLevelIndex : 0;
                bool firstLevel = levelIdx == 0;
                bool lateCampaign = levelIdx >= 10;
                float dealDur = firstLevel ? 0.16f : (lateCampaign ? 0.15f : 0.2f);
                CardDisplay dealtDisplay = display;
                bool dealtFaceUp = faceUp;
                motion.MoveTo(targetLocalPos, dealDur, () =>
                {
                    if (dealtFaceUp) dealtDisplay?.GetComponent<CardMotion>()?.PopSnap(0.18f);
                }, Quaternion.identity, Vector3.one);
                FeelFeedback.Ensure()?.CardDeal(cardObj.transform.position);
                
                if (faceUp && cardObj.GetComponent<CardDraggable>() == null)
                    cardObj.AddComponent<CardDraggable>();
                
                yield return new WaitForSeconds(firstLevel ? 0.022f : (lateCampaign ? 0.016f : 0.024f));
            }
        }

        // Let the last glide land before reflow so columns don't snap mid-flight
        int settleIdx = levelManager != null ? levelManager.currentLevelIndex : 0;
        float settleWait = settleIdx == 0 ? 0.1f : (settleIdx >= 10 ? 0.06f : 0.12f);
        yield return new WaitForSeconds(settleWait);
        RefreshAllPileLayouts();

        // Soft settle pop on each face-up column top — deal feels finished, not abrupt
        for (int i = 0; i < tableauPiles.Length; i++)
        {
            if (tableauPiles[i] == null || tableaus[i] == null || tableaus[i].Count == 0) continue;
            CardDisplay top = FindCardDisplay(tableaus[i][tableaus[i].Count - 1]);
            if (top != null && top.IsFaceUp)
                top.GetComponent<CardMotion>()?.PopSnap(0.2f);
            yield return new WaitForSecondsRealtime(0.012f);
        }

        ChangeState(new SolitairePlayState(this));
    }

    /// <summary>Used by first-session idle coaching to know the player is still exploring.</summary>
    public float LastInteractionUnscaledTime { get; private set; }

    public void MarkPlayerInteraction()
    {
        LastInteractionUnscaledTime = Time.unscaledTime;
    }

    internal void ShuffleList(List<CardData> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            CardData temp = list[i];
            int randomIndex = UnityEngine.Random.Range(i, list.Count);
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    internal void ClearBoard()
    {
        // Use Registry to find all active cards instead of FindObjectsByType
        List<CardDisplay> allCards = new List<CardDisplay>();
        if (CardRegistry.Instance != null)
        {
            allCards.AddRange(CardRegistry.Instance.GetAllCards());
        }
        else
        {
            allCards.AddRange(UnityEngine.Object.FindObjectsByType<CardDisplay>(FindObjectsInactive.Include));
        }

        foreach (var card in allCards)
        {
            if (CardPool.Instance != null)
            {
                CardPool.Instance.ReturnCard(card.gameObject);
            }
            else
            {
                if (Application.isPlaying) Destroy(card.gameObject);
                else DestroyImmediate(card.gameObject);
            }
        }

        // Clear all internal lists
        if (stock != null) stock.Clear();
        if (waste != null) waste.Clear();
        if (tableaus != null) foreach (var t in tableaus) if (t != null) t.Clear();
        if (foundations != null) foreach (var f in foundations) if (f != null) f.Clear();
        if (currentDeckPool != null) currentDeckPool.Clear();
        
        completedCardsCount = 0;
        moveCount = 0;
        lastStarCount = 3;
        stakeWarnedForStars = 0;
        stakeFinalWarnedForStars = 0;
        rewardedCategoryClears.Clear();
    }

    public void SetupPileComponents(int slotLimit)
    {
if (stockPile.GetComponent<Pile>() == null) stockPile.gameObject.AddComponent<Pile>().type = PileType.Stock;
UnityEngine.UI.Button btn = stockPile.GetComponent<UnityEngine.UI.Button>();
        if (btn == null) btn = stockPile.gameObject.AddComponent<UnityEngine.UI.Button>();
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(OnStockClicked);

        if (wastePile.GetComponent<Pile>() == null) wastePile.gameObject.AddComponent<Pile>().type = PileType.Waste;

        for (int i = 0; i < foundationPiles.Length; i++)
        {
            bool isActive = i < slotLimit;
            foundationPiles[i].gameObject.SetActive(isActive);
            if (isActive)
            {
                Pile p = foundationPiles[i].GetComponent<Pile>();
                if (p == null) p = foundationPiles[i].gameObject.AddComponent<Pile>();
                p.type = PileType.Foundation; p.index = i;

                // Initial Locking
                if (i >= (slotLimit - activeLockedSlots))
                {
                    p.SetLocked(true);
                }
                else
                {
                    p.SetLocked(false);
                }
            }
}

        for (int i = 0; i < tableauPiles.Length; i++)
        {
            if (tableauPiles[i].GetComponent<Pile>() == null)
            {
                Pile p = tableauPiles[i].gameObject.AddComponent<Pile>();
                p.type = PileType.Tableau; p.index = i;
            }
        }

        // Add visual highlights to all piles
        SetupHighlightVisuals();
    }

    public void SetupHighlightVisuals()
{
        List<Transform> allPiles = new List<Transform>();
        allPiles.Add(stockPile);
        allPiles.Add(wastePile);
        allPiles.AddRange(foundationPiles);
        allPiles.AddRange(tableauPiles);

        foreach (Transform pTransform in allPiles)
        {
            if (pTransform == null) continue;
            Pile p = pTransform.GetComponent<Pile>();
            if (p == null) continue;

            if (p.highlightImage == null)
            {
                // Create a simple highlight child
                GameObject hl = new GameObject("Highlight", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                hl.transform.SetParent(pTransform, false);
                hl.transform.SetAsFirstSibling();
                
                RectTransform rt = hl.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = new Vector2(10, 10); // Slightly larger than parent

                UnityEngine.UI.Image img = hl.GetComponent<UnityEngine.UI.Image>();
                img.color = new Color(1, 1, 0, 0.4f); // Golden glow
                
                p.highlightImage = img;
                hl.SetActive(false);
            }

            if (p.silhouetteImage == null)
            {
                // Create a silhouette child
                GameObject sil = new GameObject("Silhouette", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                sil.transform.SetParent(pTransform, false);
                sil.transform.SetAsFirstSibling(); // Silhouette behind cards but potentially above highlight? 
                // Let's put highlight first, then silhouette.
                
                RectTransform rt = sil.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;

                UnityEngine.UI.Image img = sil.GetComponent<UnityEngine.UI.Image>();
                float silA = p.type == PileType.Foundation ? 0.4f : 0.3f;
                img.color = new Color(1, 1, 1, silA);
                img.raycastTarget = false;
                
                p.silhouetteImage = img;

                // Apply initial sprite from theme if possible
                if (currentLevelTheme != null)
                {
                    if (p.type == PileType.Foundation) img.sprite = currentLevelTheme.foundationSilhouette;
                    if (p.type == PileType.Tableau) img.sprite = currentLevelTheme.tableauSilhouette;
                }
            }

            // Fix Tableau pile alignment discrepancy (align Highlight and Silhouette with the first card)
            if (p.type == PileType.Tableau)
            {
                float cardWidth = 150f;
                float cardHeight = 210f;
                if (cardPrefab != null)
                {
                    RectTransform cardRt = cardPrefab.GetComponent<RectTransform>();
                    if (cardRt != null)
                    {
                        cardWidth = cardRt.rect.width;
                        cardHeight = cardRt.rect.height;
                    }
                }

                if (p.highlightImage != null)
                {
                    RectTransform rt = p.highlightImage.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 1.0f);
                    rt.anchorMax = new Vector2(0.5f, 1.0f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = Vector2.zero;
                    rt.sizeDelta = new Vector2(cardWidth + 10f, cardHeight + 10f);
                }

                if (p.silhouetteImage != null)
                {
                    RectTransform rt = p.silhouetteImage.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 1.0f);
                    rt.anchorMax = new Vector2(0.5f, 1.0f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = Vector2.zero;
                    rt.sizeDelta = new Vector2(cardWidth, cardHeight);
                }
            }
        }
    }

    public void HighlightValidMoves(CardData cardData, Pile sourcePile = null, int cardsToPlace = 1)
    {
        if (cardData == null) return;
        if (foundationPiles == null || tableauPiles == null) return;

        bool landscape = Screen.width > Screen.height;
        Color foundationColor = new Color(1f, 0.92f, 0.42f, landscape ? 0.92f : 0.7f);
        Color tableauColor = Color.yellow;
        if (currentLevelTheme != null) tableauColor = currentLevelTheme.primaryUIColor;
        tableauColor.a = landscape ? 0.78f : 0.58f;
        // Nebula free-stack window: lilac legal drops so the override reads on the board.
        if (AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive)
        {
            foundationColor = new Color(0.72f, 0.48f, 1f, landscape ? 0.92f : 0.7f);
            tableauColor = new Color(0.72f, 0.48f, 1f, landscape ? 0.78f : 0.58f);
        }

        var pulseTargets = new List<Transform>();
        bool any = false;

        // Foundations read gold (goal); tableaus use theme color
        if (cardsToPlace <= 1)
        {
            for (int i = 0; i < foundationPiles.Length; i++)
            {
                if (foundationPiles[i] == null) continue;
                if (foundationPiles[i].gameObject.activeSelf && CanMoveToFoundation(cardData, i))
                {
                    foundationPiles[i].GetComponent<Pile>()?.SetHighlight(true, foundationColor);
                    CelestialVFXManager.Ensure()?.PlaySoftSpark(foundationPiles[i].position);
                    ComboRingVfx.Ensure()?.Pulse(foundationPiles[i].position, 1);
                    pulseTargets.Add(foundationPiles[i]);
                    any = true;
                }
            }
        }

        for (int i = 0; i < tableauPiles.Length; i++)
        {
            if (sourcePile != null && sourcePile.type == PileType.Tableau && sourcePile.index == i)
                continue;
            if (tableauPiles[i] == null) continue;
            if (MoveToTableauCheck(cardData, i, cardsToPlace))
            {
                tableauPiles[i].GetComponent<Pile>()?.SetHighlight(true, tableauColor);
                CelestialVFXManager.Ensure()?.PlaySoftSpark(tableauPiles[i].position);
                pulseTargets.Add(tableauPiles[i]);
                any = true;
            }
        }

        // Sparks only — drag-lift already plays flick SFX.
        if (any)
        {
            MobileHaptics.Light();
            ValidTargetPulse.Ensure()?.Begin(pulseTargets);
        }
    }

    public void ClearHighlights()
    {
        ValidTargetPulse.Ensure()?.End();
        List<Transform> allPiles = new List<Transform>();
        if (stockPile != null) allPiles.Add(stockPile);
        if (wastePile != null) allPiles.Add(wastePile);
        if (foundationPiles != null) allPiles.AddRange(foundationPiles);
        if (tableauPiles != null) allPiles.AddRange(tableauPiles);

        foreach (Transform p in allPiles)
        {
            if (p != null) p.GetComponent<Pile>()?.SetHighlight(false);
        }
    }

    public bool HasActiveHighlights()
    {
        List<Transform> allPiles = new List<Transform>();
        if (foundationPiles != null) allPiles.AddRange(foundationPiles);
        if (tableauPiles != null) allPiles.AddRange(tableauPiles);
        foreach (Transform p in allPiles)
        {
            if (p == null) continue;
            var pile = p.GetComponent<Pile>();
            if (pile != null && pile.highlightImage != null && pile.highlightImage.gameObject.activeSelf)
                return true;
        }
        return false;
    }

    public void TryAutoMove(GameObject cardObj, Transform originalParent)
    {
        CardDisplay display = cardObj.GetComponent<CardDisplay>();
        if (display == null || !display.IsFaceUp) return;
        
        CardData cardData = display.cardData;
        Pile sourcePile = originalParent.GetComponent<Pile>();
        if (sourcePile == null) return;

        // Gather the stack from this card up
        List<CardData> stackData = new List<CardData>();
        stackData.Add(cardData);
        int myIndex = cardObj.transform.GetSiblingIndex();
        
        for (int i = myIndex + 1; i < originalParent.childCount; i++)
        {
            CardDisplay childDisplay = originalParent.GetChild(i).GetComponent<CardDisplay>();
            if (childDisplay != null)
            {
                if (!childDisplay.IsFaceUp) return; // Cannot move card with face-down cards on top
                stackData.Add(childDisplay.cardData);
            }
        }

        // Verify sequence
        if (!SolitaireRules.IsValidSequence(stackData)) return;

        // 1. Try Foundation slots (Only for single top cards)
        if (stackData.Count == 1)
        {
            for (int i = 0; i < foundationPiles.Length; i++)
            {
                if (foundationPiles[i].gameObject.activeSelf && CanMoveToFoundation(cardData, i))
                {
                    Pile targetPile = foundationPiles[i].GetComponent<Pile>();
                    // Double-tap auto-foundation should feel intentional
                    cardObj.GetComponent<CardMotion>()?.PopSnap(0.28f);
                    FeelFeedback.Ensure()?.AutoMoveTrail(cardObj.transform.position, foundationPiles[i].position, true);
                    AutoMoveFoundationCue.Play(foundationPiles[i].position);
                    if (sourcePile.type == PileType.Waste)
                        WasteToFoundationCue.Play(cardObj.transform.position, foundationPiles[i].position);
                    solitaireHistory.PushAndExecute(new MoveCardCommand(this, stackData, sourcePile, targetPile));
                    return;
                }
            }
        }

        // 2. Prefer tableau moves that reveal a buried card, then any legal park
        int revealTarget = -1;
        int anyTarget = -1;
        for (int i = 0; i < tableauPiles.Length; i++)
        {
            if (sourcePile.type == PileType.Tableau && sourcePile.index == i) continue;
            if (!MoveToTableauCheck(cardData, i, stackData.Count)) continue;
            anyTarget = i;
            if (sourcePile.type == PileType.Tableau && sourcePile.index >= 0 && sourcePile.index < tableaus.Length)
            {
                var col = tableaus[sourcePile.index];
                int moved = stackData.Count;
                int remain = col.Count - moved;
                if (remain > 0)
                {
                    // Face-down under the stack means this auto-move reveals
                    CardDisplay buried = FindCardDisplay(col[remain - 1]);
                    if (buried != null && !buried.IsFaceUp) revealTarget = i;
                }
            }
            if (revealTarget >= 0) break;
        }

        int pick = revealTarget >= 0 ? revealTarget : anyTarget;
        if (pick >= 0)
        {
            Pile targetPile = tableauPiles[pick].GetComponent<Pile>();
            cardObj.GetComponent<CardMotion>()?.PopSnap(0.18f);
            FeelFeedback.Ensure()?.AutoMoveTrail(cardObj.transform.position, tableauPiles[pick].position);
            TableauAutoMoveCue.Play(tableauPiles[pick].position);
            solitaireHistory.PushAndExecute(new MoveCardCommand(this, stackData, sourcePile, targetPile, true));
            return;
        }
        
        // No valid move: juice feedback + short tip so double-tap isn't a silent reject
        cardObj.GetComponent<CardMotion>()?.Shake();
        FeelFeedback.Ensure()?.InvalidMove(cardObj.transform.position);
        DoubleTapMiss.Play(cardObj.transform.position);
        PlayFeedbackToast.Ensure()?.Show("No auto-move — drag or draw", 1.25f);
    }

    private bool CanMoveToFoundation(CardData cardData, int index)
    {
        Pile p = foundationPiles[index].GetComponent<Pile>();
        if (p != null && p.isLocked) return false;
        
        return SolitaireRules.CanMoveToFoundation(cardData, foundations[index], foundationCategories[index]);
    }

    CardData DrawFromStock()
{
        if (stock.Count == 0) return null;
        CardData card = stock[0]; stock.RemoveAt(0);
        return card;
    }

    public void OnStockClicked()
    {
        if (!IsPlayInputAllowed || isResetting || CardDraggable.IsAnyDragging) return;

        if (stock.Count > 0)
        {
            solitaireHistory.PushAndExecute(new DrawStockCommand(this, stock[0]));
        }
        else if (waste.Count > 0)
        {
            FeelFeedback.Ensure()?.StockRecycle(
                stockPile != null ? stockPile.position : Vector3.zero,
                waste != null ? waste.Count : 0);
            solitaireHistory.PushAndExecute(new ResetStockCommand(this));
            resetStockCoroutine = StartCoroutine(ResetStockRoutine());
        }
        else
        {
            // Empty stock + waste — gritty dead-click (mid-play, not celebration copy).
            FeelFeedback.Ensure()?.EmptyStockGrit(stockPile != null ? stockPile.position : Vector3.zero);
            stockPile?.GetComponent<CardMotion>()?.Shake();
            GritShakeAmp.MaybeShake(stockPile, EmptyStockGritEscalate.Ensure()?.LastStreak ?? 0);
        }
    }

    internal void CancelStockReset()
    {
        if (resetStockCoroutine != null)
        {
            StopCoroutine(resetStockCoroutine);
            resetStockCoroutine = null;
        }
        isResetting = false;

        // Stop recycle tweens so their completion callbacks cannot return cards after undo rebuilds
        CancelMotionsUnder(wastePile);
        CancelMotionsUnder(stockPile);
    }

    private void CancelMotionsUnder(Transform pile)
    {
        if (pile == null) return;
        foreach (Transform child in pile)
            child.GetComponent<CardMotion>()?.Cancel();
    }

    internal void RebuildWasteVisuals(List<CardData> wasteCards)
    {
        CancelMotionsUnder(wastePile);
        CancelMotionsUnder(stockPile);

        // Clear any lingering waste/stock card visuals mid-reset
        List<CardDisplay> activeCards = new List<CardDisplay>();
        if (CardRegistry.Instance != null)
            activeCards.AddRange(CardRegistry.Instance.GetAllCards());
        else
            activeCards.AddRange(Object.FindObjectsByType<CardDisplay>(FindObjectsInactive.Include));

        foreach (var display in activeCards)
        {
            if (display == null) continue;
            if (display.transform.parent == wastePile || display.transform.parent == stockPile)
            {
                if (CardPool.Instance != null)
                    CardPool.Instance.ReturnCard(display.gameObject);
                else if (Application.isPlaying)
                    Destroy(display.gameObject);
                else
                    DestroyImmediate(display.gameObject);
            }
        }

        foreach (var card in wasteCards)
        {
            GameObject cardObj;
            if (CardPool.Instance != null)
                cardObj = CardPool.Instance.GetCard(wastePile);
            else
                cardObj = Instantiate(cardPrefab, wastePile);

            CardDisplay display = cardObj.GetComponent<CardDisplay>();
            display.SetCard(card);
            display.Flip(true);
            display.ApplyTheme(currentLevelTheme);
            if (cardObj.GetComponent<CardDraggable>() == null)
                cardObj.AddComponent<CardDraggable>();
        }

        RefreshPileVisuals(PileType.Waste, 0);
    }

    private IEnumerator ResetStockRoutine()
    {
        isResetting = true;
        int recycled = 0;
        // Get all cards in waste in reverse order (top to bottom)
        List<Transform> wasteCards = new List<Transform>();
        foreach (Transform child in wastePile) wasteCards.Add(child);
        wasteCards.Reverse();

        foreach (Transform card in wasteCards)
        {
            recycled++;
            card.SetParent(stockPile, true);
            card.GetComponent<CardMotion>()?.MoveTo(Vector3.zero, 0.14f, () => {
                if (CardPool.Instance != null)
                {
                    CardPool.Instance.ReturnCard(card.gameObject);
                }
                else
                {
                    if (Application.isPlaying) Destroy(card.gameObject);
                    else DestroyImmediate(card.gameObject);
                }
            }, Quaternion.identity, Vector3.zero);
            
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCardFlick();
            yield return new WaitForSeconds(0.015f);
        }

        // Stock pile “refilled” beat
        if (stockPile != null)
        {
            var stockMotion = stockPile.GetComponent<CardMotion>();
            if (stockMotion == null) stockMotion = stockPile.gameObject.AddComponent<CardMotion>();
            stockMotion.PopSnap(0.34f);
            Pile stock = stockPile.GetComponent<Pile>();
            if (stock != null)
            {
                stock.SetHighlight(true, new Color(0.72f, 0.92f, 1f, 0.48f));
                FlashPileHighlight(stock, 0.4f);
            }
        }
        if (recycled > 0)
            PlayFeedbackToast.Ensure()?.Show($"Stock refreshed — {recycled} cards", 1.45f);

        isResetting = false;
        resetStockCoroutine = null;
    }

    public bool TryMoveCard(GameObject cardObj, GameObject target, Transform originalParent)
    {
        CardDisplay cardDisplay = cardObj.GetComponent<CardDisplay>();
        CardData cardData = cardDisplay.cardData;
        Pile targetPile = target.GetComponentInParent<Pile>();
        if (targetPile == null) return false;
        Pile sourcePile = originalParent.GetComponent<Pile>();
        if (sourcePile == null) return false;

        // Dropping onto the same pile would Add+Remove and duplicate CardData refs
        if (sourcePile == targetPile ||
            (sourcePile.type == targetPile.type && sourcePile.index == targetPile.index))
            return false;

        // Detect if we are moving a stack (children of cardObj)
        List<CardData> stackData = new List<CardData>();
        stackData.Add(cardData);
        foreach (Transform child in cardObj.transform)
        {
            CardDisplay childDisplay = child.GetComponent<CardDisplay>();
            if (childDisplay != null) stackData.Add(childDisplay.cardData);
        }

        bool success = false;
        switch (targetPile.type)
        {
            case PileType.Foundation:
                if (stackData.Count == 1) success = CanMoveToFoundation(cardData, targetPile.index);
                break;
            case PileType.Tableau:
                success = MoveToTableauCheck(cardData, targetPile.index, stackData.Count);
                // Teach capacity tension: same-category drop that only fails the height cap
                if (!success && activeTableauCapacity > 0
                    && tableaus[targetPile.index].Count + stackData.Count > activeTableauCapacity)
                {
                    bool catOk = tableaus[targetPile.index].Count == 0
                        || tableaus[targetPile.index][tableaus[targetPile.index].Count - 1].category == cardData.category
                        || (AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive);
                    if (catOk)
                    {
                        bool voidBoard = activeLevel != null &&
                            (activeLevel.isTheVoid || activeLevel.foundationSlots == 0);
                        string msg;
                        if (voidBoard)
                        {
                            string flavor = DailyChallengeManager.DisplayNameForArchetypeId(
                                activeLevel != null ? activeLevel.dailyArchetypeId : null);
                            string head = string.IsNullOrEmpty(flavor) ? "Void" : flavor;
                            msg = $"{head} cap {activeTableauCapacity} — clear a pure run!";
                            if (ProgressionManager.Instance != null
                                && !ProgressionManager.Instance.HasClearedDailyToday()
                                && ProgressionManager.Instance.GetDailyStreak() > 0
                                && DailyChallengeManager.HoursUntilLocalMidnight() <= 6)
                                msg += $" · {DailyRetentionCopy.DiesInClock(ProgressionManager.Instance.GetDailyStreak())}";
                        }
                        else if (activeLevel != null && activeLevel.isDailyChallenge
                            && activeLevel.dailyArchetypeId == "CapSqueeze")
                        {
                            msg = $"Cap Squeeze full ({activeTableauCapacity}) — clear space!";
                            if (ProgressionManager.Instance != null
                                && !ProgressionManager.Instance.HasClearedDailyToday()
                                && ProgressionManager.Instance.GetDailyStreak() > 0
                                && DailyChallengeManager.HoursUntilLocalMidnight() <= 6)
                                msg += $" · {DailyRetentionCopy.AtRiskClock(ProgressionManager.Instance.GetDailyStreak())}";
                        }
                        else
                            msg = $"Column full ({activeTableauCapacity}) — clear space!";
                        PlayFeedbackToast.Ensure()?.Show(msg, 1.85f);
                    }
                }
                break;
        }

        // One clear locked-reject beat — LockedPileReject owns it (no stacked cancel thud).
        if (!success && targetPile.type == PileType.Foundation && targetPile.isLocked)
            FeelFeedback.Ensure()?.LockedPileReject(targetPile.transform.position);

        if (success)
        {
            solitaireHistory.PushAndExecute(new MoveCardCommand(this, stackData, sourcePile, targetPile, targetPile.type == PileType.Tableau));
            lastMovedCard = cardData;

            // Post-move Anomaly Logic
            if (cardData.anomaly != AnomalyType.None && AnomalySystem.Instance != null)
            {
                AnomalySystem.Instance.TriggerAnomaly(cardData.anomaly, this, cardDisplay, targetPile);
            }
        }
        return success;
    }

    void RemoveFromSource(CardData cardData, Transform originalParent)
{
        Pile sourcePile = originalParent.GetComponent<Pile>();
        if (sourcePile == null) return;

        switch (sourcePile.type)
        {
            case PileType.Waste: waste.Remove(cardData); break;
            case PileType.Foundation: 
                foundations[sourcePile.index].Remove(cardData); 
                // Fix: If foundation becomes empty, clear the category so it can be reused
                if (foundations[sourcePile.index].Count == 0)
                {
                    foundationCategories[sourcePile.index] = null;
                }
                break;
            case PileType.Tableau:
                tableaus[sourcePile.index].Remove(cardData);
                // Reveal logic: Flip the next top card
                if (originalParent.childCount > 0)
                {
                    Transform lastChild = originalParent.GetChild(originalParent.childCount - 1);
                    CardDisplay nextDisplay = lastChild.GetComponent<CardDisplay>();
                    if (nextDisplay != null)
                    {
                        if (!nextDisplay.IsFaceUp)
                        {
                            nextDisplay.Flip(true, animate: true);
                            if (lastChild.GetComponent<CardDraggable>() == null)
                                lastChild.gameObject.AddComponent<CardDraggable>();
                            FirstSessionHook.Instance?.NotifyTableauCardRevealed();
                        }
                        
                        // If it's face-up but was a mystery card, reveal it now
                        if (nextDisplay.IsMystery)
                        {
                            nextDisplay.RevealMystery();
                        }
                    }
}
                break;
        }
    }

    public bool IsDifferentColorGroup(CardCategory cat1, CardCategory cat2)
    {
        return levelManager.IsDifferentColorGroup(cat1, cat2);
    }

    public void CheckAllCompletions()
    {
        for (int i = 0; i < foundationPiles.Length; i++) InternalCheckCategoryCompletion(i);
        for (int i = 0; i < tableauPiles.Length; i++) CheckTableauCompletion(i);
        
        // Always check win condition after completions to ensure any state change triggers it
        CheckWinCondition();
    }

    internal void InternalCheckCategoryCompletion(int index)
    {
        CardCategory? cat = foundationCategories[index];
        List<CardData> foundation = foundations[index];
        
        // Update Milestone Aura
        Pile p = foundationPiles[index].GetComponent<Pile>();
        if (p != null)
        {
            if (cat == null)
            {
                p.UpdateFoundationAura(0, 1, Color.white);
            }
            else if (activeCategorySizes.TryGetValue(cat.Value, out int targetSize))
            {
                Color categoryColor = Color.white;
                if (currentLevelTheme != null)
                {
                    var visuals = currentLevelTheme.GetVisuals(cat.Value);
                    if (visuals != null) categoryColor = visuals.categoryColor;
                }
                p.UpdateFoundationAura(foundation.Count, targetSize, categoryColor);
            }
        }

        if (cat == null) return;
        
        int targetSizeFinal = 0;
        if (activeCategorySizes.TryGetValue(cat.Value, out targetSizeFinal))
        {
            if (foundation.Count >= targetSizeFinal)
            {
ShipLog.Info($"[Completion] Foundation {index} completed category {cat.Value} ({foundation.Count}/{targetSizeFinal})!");

                int factsBefore = CollectionManager.Instance != null ? CollectionManager.Instance.GetDiscoveredCount() : 0;
                if (CollectionManager.Instance != null)
                {
                    CollectionManager.Instance.DiscoverCardBatch(foundation, cat);
                }
                int factsGained = CollectionManager.Instance != null
                    ? CollectionManager.Instance.GetDiscoveredCount() - factsBefore
                    : 0;
                FirstSessionHook.Instance?.NotifyCategoryCleared(Mathf.Max(1, factsGained));

                GrantCategoryClearCoins(cat.Value);
                completedCardsCount += foundation.Count;
                
                bool isFinalPile = completedCardsCount >= totalCardsInCurrentGame;

                List<Transform> cardsToMove = new List<Transform>();
                foreach (Transform child in foundationPiles[index]) 
                {
                    if (child.name != "Highlight") cardsToMove.Add(child);
                }

                if (!isFinalPile)
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayCelestialCleanup();

                    if (CelestialVFXManager.Instance != null)
                    {
                        CelestialVFXManager.Instance.PlayCleanupEffect(cardsToMove, Vector3.zero);
                    }
                    else
                    {
                        for (int i = 0; i < cardsToMove.Count; i++)
                        {
                            Transform card = cardsToMove[i];
                            card.SetParent(completedPile, true);
                            CardMotion cm = card.GetComponent<CardMotion>();
                            if (cm == null) cm = card.gameObject.AddComponent<CardMotion>();
                            StartCoroutine(DelayedMoveToCompleted(cm, i * 0.03f));
                        }
                    }
                }

                foundation.Clear(); 
foundationCategories[index] = null; // Release the slot

                if (categoryParticles != null)
                {
                    categoryParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    categoryParticles.transform.position = foundationPiles[index].position;
                    categoryParticles.Play();
                }

                FeelFeedback.Ensure()?.CategoryClear(foundationPiles[index].position, isFinalPile);
                // Clear juice: punchier than a normal move — this is the mid-run dopamine beat
                if (ScreenShake.Instance != null) ScreenShake.Instance.Shake(0.19f, 0.15f);
                if (CelestialJuiceManager.Instance != null) CelestialJuiceManager.Instance.PulseBloom(2.95f, 0.44f);
                MobileHaptics.Light();
                if (!isFinalPile)
                {
                    int remaining = totalCardsInCurrentGame - completedCardsCount;
                    string clearMsg = remaining <= 10
                        ? $"{cat.Value} cleared — {remaining} left, finish them!"
                        : $"{cat.Value} cleared — {remaining} cards remain";
                    PlayFeedbackToast.Ensure()?.Show(clearMsg, 2.25f);
                }

                CheckWinCondition();

                // Unlock the next locked slot
                for (int i = 0; i < foundationPiles.Length; i++)
                {
                    Pile lockedPile = foundationPiles[i].GetComponent<Pile>();
                    if (lockedPile != null && lockedPile.isLocked)
                    {
                        lockedPile.SetLocked(false);
                        FeelFeedback.Ensure()?.FoundationUnlock(foundationPiles[i].position);
                        lockedPile.SetHighlight(true, new Color(0.88f, 1f, 0.58f, 0.88f));
                        FlashPileHighlight(lockedPile, 1.7f);
                        var unlockMotion = lockedPile.GetComponent<CardMotion>()
                            ?? lockedPile.gameObject.AddComponent<CardMotion>();
                        unlockMotion.PopSnap(0.82f);
                        PlayFeedbackToast.Ensure()?.Show("Foundation unlocked!", 1.9f);
                        ShipLog.Info($"[Unlocking] Foundation Slot {i} has been unlocked by celestial progress!");
                        break;
                    }
                }
}
        }
    }

    private void CheckTableauCompletion(int index)
    {
        List<CardData> tableau = tableaus[index];
        if (tableau.Count == 0) return;

        CardCategory cat = tableau[0].category;
        int requiredSize = 0;
        if (!activeCategorySizes.TryGetValue(cat, out requiredSize)) return;

        if (tableau.Count >= requiredSize)
        {
            // Verify all cards in the column are of the same category (ranks no longer need to be sequential)
            for (int i = 0; i < requiredSize; i++)
            {
                if (tableau[i].category != cat) 
                    return;
            }

            ShipLog.Info($"[Completion] Tableau {index} completed category {cat}!");

            int factsBefore = CollectionManager.Instance != null ? CollectionManager.Instance.GetDiscoveredCount() : 0;
            if (CollectionManager.Instance != null)
            {
                CollectionManager.Instance.DiscoverCardBatch(tableau, cat);
            }
            int factsGained = CollectionManager.Instance != null
                ? CollectionManager.Instance.GetDiscoveredCount() - factsBefore
                : 0;
            FirstSessionHook.Instance?.NotifyCategoryCleared(Mathf.Max(1, factsGained));

            GrantCategoryClearCoins(cat);
            completedCardsCount += requiredSize;
            bool isFinal = completedCardsCount >= totalCardsInCurrentGame;
            
            List<Transform> cardsToMove = new List<Transform>();
            foreach (Transform child in tableauPiles[index])
            {
                if (child.name != "Highlight") cardsToMove.Add(child);
            }

            if (!isFinal)
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCelestialCleanup();

                if (CelestialVFXManager.Instance != null)
                {
                    CelestialVFXManager.Instance.PlayCleanupEffect(cardsToMove, Vector3.zero);
                }
                else
                {
                    for (int i = 0; i < cardsToMove.Count; i++)
                    {
                        Transform card = cardsToMove[i];
                        card.SetParent(completedPile, true);
                        CardMotion cm = card.GetComponent<CardMotion>();
                        if (cm == null) cm = card.gameObject.AddComponent<CardMotion>();
                        StartCoroutine(DelayedMoveToCompleted(cm, i * 0.03f));
                    }
                }
            }

            tableau.Clear();
            
            if (categoryParticles != null)
            {
                categoryParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                categoryParticles.transform.position = tableauPiles[index].position;
                categoryParticles.Play();
            }

            FeelFeedback.Ensure()?.CategoryClear(tableauPiles[index].position, isFinal);
            if (ScreenShake.Instance != null) ScreenShake.Instance.Shake(0.19f, 0.15f);
            if (CelestialJuiceManager.Instance != null) CelestialJuiceManager.Instance.PulseBloom(2.95f, 0.44f);
            MobileHaptics.Light();
            if (!isFinal)
            {
                int remaining = totalCardsInCurrentGame - completedCardsCount;
                string clearMsg = remaining <= 8
                    ? $"{cat} cleared in columns — {remaining} left!"
                    : $"{cat} cleared in columns — {remaining} remain";
                PlayFeedbackToast.Ensure()?.Show(clearMsg, 2.25f);
            }

            CheckWinCondition();

            for (int i = 0; i < foundationPiles.Length; i++)
            {
                Pile lockedPile = foundationPiles[i].GetComponent<Pile>();
                if (lockedPile != null && lockedPile.isLocked)
                {
                    lockedPile.SetLocked(false);
                    FeelFeedback.Ensure()?.FoundationUnlock(foundationPiles[i].position);
                    lockedPile.SetHighlight(true, new Color(0.88f, 1f, 0.58f, 0.88f));
                    FlashPileHighlight(lockedPile, 1.7f);
                    var unlockMotion = lockedPile.GetComponent<CardMotion>()
                        ?? lockedPile.gameObject.AddComponent<CardMotion>();
                    unlockMotion.PopSnap(0.82f);
                    PlayFeedbackToast.Ensure()?.Show("Foundation unlocked!", 1.9f);
                    break;
                }
            }
        }
    }

    private IEnumerator DelayedMoveToCompleted(CardMotion cm, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (cm != null && cm.gameObject.activeInHierarchy)
        {
            cm.MoveTo(Vector3.zero, 0.34f, () => {
                if (cm != null) cm.gameObject.SetActive(false); // Hide after reaching
            }, Quaternion.identity, Vector3.one);
        }
    }

    internal void InternalCheckWinCondition()
    {
        CheckWinCondition();
    }

    public List<Transform> GetAllCardTransforms()
    {
        List<Transform> transforms = new List<Transform>();
        if (CardRegistry.Instance != null)
        {
            foreach (var card in CardRegistry.Instance.GetAllCards())
            {
                if (card.gameObject.activeInHierarchy)
                    transforms.Add(card.transform);
            }
        }
        return transforms;
    }

    internal void CheckWinCondition()
    {
        if (totalCardsInCurrentGame <= 0) return;
        if (currentState is SolitaireWinState || currentState is SolitaireGameOverState) return;

        // The win condition is that all category piles are completed (cleared from board).
        if (completedCardsCount >= totalCardsInCurrentGame)
        {
            ChangeState(new SolitaireWinState(this));
        }
    }

    internal int lastStarCount = CelebrationCopy.MaxStars;
    private Coroutine moveHudFlashRoutine;
    /// <summary>Star tier we already warned for at 2-moves-left (so 3★→2★ and 2★→1★ each get a cue).</summary>
    internal int stakeWarnedForStars;
    /// <summary>Star tier we already warned for at last-move-before-drop.</summary>
    internal int stakeFinalWarnedForStars;

    /// <summary>Current win Astral Coin stake (stars + first-clear/boss), matching the move HUD.</summary>
    public int GetCurrentWinStake(out int currentStars)
    {
        currentStars = CelebrationCopy.MaxStars;
        if (activeLevel != null)
            currentStars = CelebrationCopy.StarsFromMoves(moveCount, activeLevel.threeStarMoves, activeLevel.twoStarMoves);

        int levelIndex = levelManager != null ? levelManager.currentLevelIndex : -2;
        bool isCampaign = levelIndex >= 0;
        int prevBest = (isCampaign && ProgressionManager.Instance != null)
            ? ProgressionManager.Instance.GetStars(levelIndex)
            : 0;
        string levelName = activeLevel != null ? activeLevel.levelName : null;
        bool bossNode = AbilityEconomy.IsBossLevel(levelName, levelIndex);
        return AbilityEconomy.WinPayout(currentStars, prevBest, isCampaign, bossNode, out _);
    }

    /// <summary>Moves until the next star (and coin stake) drop, or -1 if already at 1★ / no level.</summary>
    public int MovesUntilStarDrop()
    {
        if (activeLevel == null) return -1;
        GetCurrentWinStake(out int currentStars);
        if (currentStars < 2) return -1;
        int ceiling = currentStars >= 3 ? activeLevel.threeStarMoves : activeLevel.twoStarMoves;
        return ceiling - moveCount;
    }

    /// <summary>Compact live stake for the move HUD — honest on revisits.</summary>
    /// <param name="fullStake">Full <see cref="AbilityEconomy.WinPayout"/> (stars + first/boss).</param>
    private static string FormatStakeLabel(int currentStars, int prevBest, bool isCampaign, int fullStake, bool bossNode, bool firstClear)
    {
        string core;
        if (!isCampaign || prevBest <= 0)
            core = $"{fullStake}c @{currentStars}★";
        else
        {
            int gained = Mathf.Max(0, currentStars - prevBest);
            core = gained > 0 ? $"{fullStake}c +{gained}★" : $"{fullStake}c revisit";
        }

        if (firstClear && isCampaign) core += " · first";
        if (bossNode) core += " · boss";
        if (currentStars <= 1) core += " · floor";
        return core;
    }

    /// <summary>
    /// Mid-hand drip so abilities stay fundable during a level, not only at victory.
    /// Once per category per deal (undo-safe against farming).
    /// </summary>
    private void GrantCategoryClearCoins(CardCategory category)
    {
        if (rewardedCategoryClears.Contains(category)) return;
        rewardedCategoryClears.Add(category);

        int drip = AbilityEconomy.CategoryClearDrip;
        int previousCoins = ProgressionManager.Instance != null
            ? ProgressionManager.Instance.GetCoins()
            : 0;
        int walletAfter = previousCoins + drip;
        string unlock = AbilityEconomy.DripUnlockCue(previousCoins, walletAfter);

        // Mark affordable tips before HUD refresh so the drip toast owns the unlock beat.
        if (!string.IsNullOrEmpty(unlock) && ProgressionManager.Instance != null)
        {
            if (AbilityEconomy.CrossedCost(previousCoins, walletAfter, AbilityEconomy.SightCostDefault))
                ProgressionManager.Instance.MarkTipSeen(AbilityTips.SightAffordable);
            else if (AbilityEconomy.CrossedCost(previousCoins, walletAfter, AbilityEconomy.PullCostDefault))
                ProgressionManager.Instance.MarkTipSeen(AbilityTips.PullAffordable);
            else if (AbilityEconomy.CrossedCost(previousCoins, walletAfter, AbilityEconomy.NebulaCostDefault))
                ProgressionManager.Instance.MarkTipSeen(AbilityTips.NebulaAffordable);
        }

        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.AddCoins(drip);
            if (AbilitySystem.Instance != null)
                AbilitySystem.Instance.UpdateHUDCoins();
        }

        string coinWord = AbilityEconomy.CoinWord(drip);
        int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : walletAfter;
        bool firstDrip = ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.CategoryDrip);
        if (firstDrip && ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.CategoryDrip);
            string walletCue = AbilityEconomy.WalletCue(wallet);
            string firstMsg = $"+{drip} {coinWord} · clears fund abilities mid-hand · {walletCue}";
            if (!string.IsNullOrEmpty(unlock))
                firstMsg = $"+{drip} {coinWord} · {unlock} · clears fund abilities · {walletCue}";
            PlayFeedbackToast.Ensure()?.Show(firstMsg, 2.2f);
        }
        else if (!string.IsNullOrEmpty(unlock))
        {
            string unlockLine = unlock;
            if (AbilitySystem.Instance != null)
            {
                if (unlock.StartsWith("Sight") && AbilitySystem.Instance.HasMysteriesOnBoard())
                    unlockLine += " · mysteries waiting";
                else if (unlock.StartsWith("Pull") && AbilitySystem.Instance.HasLegalPullTargets())
                    unlockLine += " · tops waiting";
            }
            PlayFeedbackToast.Ensure()?.Show(
                $"+{drip} {coinWord} · {unlockLine} · {AbilityEconomy.WalletCue(wallet)}", 1.8f);
        }
        else
        {
            PlayFeedbackToast.Ensure()?.Show(
                $"+{drip} {coinWord} · {AbilityEconomy.WalletCue(wallet)}", 1.2f);
        }
    }

    public void ShowVictoryUI(int stars, int coinsEarned, string dailySummary = null, int previousBestStars = 0)
    {
        if (victoryPanel == null) return;
        // Celebration UX owns panel copy/CTA/move readout; playability #3 adds layout fit + continue pulse
        VictoryPanelController.AttachAndPresent(victoryPanel, this, stars, coinsEarned, previousBestStars);
        LandscapePanelFit.EnsureOn(victoryPanel);

        string starLine = stars >= 3 ? "Perfect clear — 3★!" : (stars == 2 ? "Solid clear — 2★" : "Cleared — 1★");
        PlayFeedbackToast.Ensure()?.Show($"{starLine}  ·  +{coinsEarned} coins", 2.65f);
        if (stars >= 3)
        {
            if (CelestialJuiceManager.Instance != null) CelestialJuiceManager.Instance.PulseBloom(3.95f, 0.56f);
            if (ScreenShake.Instance != null) ScreenShake.Instance.Shake(0.22f, 0.15f);
            MobileHaptics.Light();
        }

        EnsureVictoryAtlasLine();

        // One-more-level hook: name the next node; early session uses KEEP GOING.
        // Soft pulse so the continue CTA reads as the victory climax (copy already set by Present).
        Transform nlBtn = victoryPanel.transform.Find("NextLevelButton");
        if (nlBtn == null)
            nlBtn = victoryPanel.transform.Find("ButtonContainer/NextLevelButton");
        if (nlBtn != null)
        {
            if (levelManager != null)
            {
                int nextIdx = levelManager.currentLevelIndex + 1;
                var label = nlBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (label != null)
                {
                    bool early = FirstSessionHook.Instance != null && FirstSessionHook.Instance.IsEarlySession();
                    if (early)
                    {
                        // Name the next board so KEEP GOING reads as a deal, not a vague CTA.
                        label.text = nextIdx < levelManager.levels.Count
                            ? $"KEEP GOING · L{nextIdx + 1}"
                            : "KEEP GOING";
                    }
                    else if (nextIdx < levelManager.levels.Count && levelManager.levels[nextIdx] != null)
                    {
                        LevelData next = levelManager.levels[nextIdx];
                        string name = next.levelName;
                        if (!string.IsNullOrEmpty(name) && name.Contains(":"))
                            name = name.Substring(name.IndexOf(':') + 1).Trim();
                        bool nextIsBoss = nextIdx % 10 == 9
                            || (!string.IsNullOrEmpty(next.levelName)
                                && next.levelName.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0);
                        bool opensNewPage = nextIdx > 0 && nextIdx % 10 == 0;
                        if (opensNewPage)
                            label.text = $"NEXT PAGE: {name}";
                        else if (nextIsBoss)
                            label.text = $"BOSS: {name}";
                        else
                            label.text = $"NEXT: {name}";
                    }
                    else
                    {
                        label.text = "MAP";
                    }
                }
            }

            var juice = nlBtn.GetComponent<UIButtonJuice>();
            if (juice == null) juice = nlBtn.gameObject.AddComponent<UIButtonJuice>();
            juice.pulseScaleAmount = 0.505f;
            juice.pulseSpeed = 6.85f;
            juice.SetPulse(true);
        }

        Transform replayBtn = victoryPanel.transform.Find("PlayAgainButton");
        if (replayBtn != null)
        {
            TMPro.TextMeshProUGUI replayLabel = replayBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (replayLabel != null)
            {
                bool early = FirstSessionHook.Instance != null && FirstSessionHook.Instance.IsEarlySession();
                replayLabel.text = early ? "RETRY DEAL" : "REPLAY";
            }
        }
    }

    private IEnumerator PopVictoryCoins(Transform target)
    {
        if (target == null) yield break;
        Vector3 baseScale = Vector3.one;
        float dur = 0.45f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / dur);
            target.localScale = baseScale * (1f + 0.28f * Mathf.Sin(u * Mathf.PI));
            yield return null;
        }
        target.localScale = baseScale;
    }

    private void EnsureVictoryAtlasLine()
    {
        if (victoryPanel == null || CollectionManager.Instance == null) return;

        Transform existing = victoryPanel.transform.Find("AtlasProgressLine");
        GameObject go;
        if (existing != null) go = existing.gameObject;
        else
        {
            go = new GameObject("AtlasProgressLine", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            go.transform.SetParent(victoryPanel.transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.18f);
            rt.anchorMax = new Vector2(0.5f, 0.18f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(640f, 36f);
            rt.anchoredPosition = Vector2.zero;
        }

        var tmp = go.GetComponent<TMPro.TextMeshProUGUI>();
        tmp.fontSize = 18f;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.color = new Color(0.78f, 0.88f, 1f, 0.95f);
        tmp.raycastTarget = false;

        CollectionManager.Instance.GetAtlasTotals(out int collected, out int total);
        int sessionNew = CollectionManager.Instance.GetSessionNewCount();
        if (total > 0)
        {
            if (sessionNew > 0)
                tmp.text = $"Eternal Atlas · +{sessionNew} this clear · {collected}/{total} leaves";
            else
                tmp.text = $"Eternal Atlas · {collected}/{total} leaves restored";
        }
        else
        {
            tmp.text = sessionNew > 0
                ? $"Eternal Atlas · +{sessionNew} leaves this clear"
                : "Eternal Atlas · open the journal to browse restored leaves";
        }

        if (!string.IsNullOrEmpty(dailySummary))
            PlayFeedbackToast.Ensure()?.Show(dailySummary, 4.2f);
    }

    private CardDisplay GetTopCard(Transform pile)
    {
        for (int i = pile.childCount - 1; i >= 0; i--)
        {
            CardDisplay display = pile.GetChild(i).GetComponent<CardDisplay>();
            if (display != null) return display;
        }
        return null;
    }

    public void ShowHint(bool quiet = false)
    {
        float hold = quiet ? 3.4f : 1.9f;
        if (!quiet)
            FirstSessionHook.Instance?.NotifyHintUsed();

        // 1. Foundation: waste first (recent draw), then tableau tops
        if (TryHintFoundation(GetTopCard(wastePile), hold)) return;

        for (int i = 0; i < tableauPiles.Length; i++)
        {
            if (TryHintFoundation(GetTopCard(tableauPiles[i]), hold)) return;
        }

        // 2. Prefer tableau moves that reveal a face-down card
        if (TryHintTableau(preferReveal: true, hold)) return;

        // 3. Waste → tableau
        CardDisplay wasteDisplay = GetTopCard(wastePile);
        if (wasteDisplay != null)
        {
            for (int k = 0; k < tableauPiles.Length; k++)
            {
                if (MoveToTableauCheck(wasteDisplay.cardData, k, 1))
                {
                    FlashHint(wasteDisplay.gameObject, tableauPiles[k], hold);
                    return;
                }
            }
        }

        // 4. Any other consolidating tableau move
        if (TryHintTableau(preferReveal: false, hold)) return;

        // 5. Draw / recycle stock
        bool canDraw = stock != null && stock.Count > 0;
        bool canRecycle = !canDraw && waste != null && waste.Count > 0;
        if (stockPile != null && (canDraw || canRecycle))
        {
            Pile stockVisual = stockPile.GetComponent<Pile>();
            if (stockVisual != null)
            {
                stockVisual.SetHighlight(true, new Color(1f, 0.92f, 0.42f, 0.62f));
                FlashPileHighlight(stockVisual, hold);
            }
            stockPile.GetComponent<CardMotion>()?.Shake();
            if (!quiet)
            {
                PlayFeedbackToast.Ensure()?.Show(
                    canDraw ? "Draw from the stock." : "Recycle the waste into the stock.",
                    2.2f);
            }
        }
        else if (!quiet)
        {
            PlayFeedbackToast.Ensure()?.Show("No moves — Undo or Restart", 1.85f);
            stockPile?.GetComponent<CardMotion>()?.Shake();
            FeelFeedback.Ensure()?.HintMiss(stockPile != null ? stockPile.position : Vector3.zero);
        }
    }

    private bool TryHintFoundation(CardDisplay display, float holdSeconds = 1.1f)
    {
        if (display == null) return false;
        for (int f = 0; f < foundationPiles.Length; f++)
        {
            if (foundationPiles[f].gameObject.activeSelf && CanMoveToFoundation(display.cardData, f))
            {
                FlashHint(display.gameObject, foundationPiles[f], holdSeconds);
                return true;
            }
        }
        return false;
    }

    private bool TryHintTableau(bool preferReveal, float holdSeconds = 1.1f)
    {
        for (int i = 0; i < tableauPiles.Length; i++)
        {
            CardDisplay bottomFaceUp = null;
            int faceUpCount = 0;
            for (int j = 0; j < tableauPiles[i].childCount; j++)
            {
                CardDisplay d = tableauPiles[i].GetChild(j).GetComponent<CardDisplay>();
                if (d != null && d.IsFaceUp)
                {
                    if (bottomFaceUp == null) bottomFaceUp = d;
                    faceUpCount++;
                }
            }
            if (bottomFaceUp == null) continue;

            bool reveals = bottomFaceUp.transform.GetSiblingIndex() > 0;
            if (preferReveal && !reveals) continue;

            List<CardData> stack = new List<CardData>();
            for (int j = bottomFaceUp.transform.GetSiblingIndex(); j < tableauPiles[i].childCount; j++)
            {
                CardDisplay d = tableauPiles[i].GetChild(j).GetComponent<CardDisplay>();
                if (d != null) stack.Add(d.cardData);
            }
            if (!SolitaireRules.IsValidSequence(stack)) continue;

            for (int k = 0; k < tableauPiles.Length; k++)
            {
                if (i == k) continue;
                if (!MoveToTableauCheck(bottomFaceUp.cardData, k, stack.Count)) continue;
                if (tableaus[k].Count == 0 && !reveals) continue; // empty parking without reveal is weak

                FlashHint(bottomFaceUp.gameObject, tableauPiles[k], holdSeconds);
                return true;
            }
        }
        return false;
    }

    private void FlashHint(GameObject cardObj, Transform target, float holdSeconds = 1.1f)
    {
        if (cardObj == null || target == null) return;
        cardObj.GetComponent<CardMotion>()?.Shake();
        FeelFeedback.Ensure()?.HintShown(cardObj.transform.position, target.position);
        Pile pile = target.GetComponent<Pile>();
        if (pile != null)
        {
            pile.SetHighlight(true, new Color(1f, 0.92f, 0.42f, 0.62f));
            FlashPileHighlight(pile, holdSeconds);
        }
        if (CelestialVFXManager.Instance != null)
            CelestialVFXManager.Instance.ShowStarlightPath(cardObj.transform.position, target.position);
    }

    /// <summary>Soft nudge after idle — visual cue; Void near-cap may whisper once.</summary>
    public void SoftIdleHint()
    {
        ShowHint(quiet: true);
        int nearCap = WarnNearCapacityColumns();
        bool voidBoard = activeLevel != null &&
            (activeLevel.isTheVoid || activeLevel.foundationSlots == 0);
        if (voidBoard && nearCap > 0 && activeTableauCapacity > 1)
        {
            string flavor = DailyChallengeManager.DisplayNameForArchetypeId(
                activeLevel != null ? activeLevel.dailyArchetypeId : null);
            string head = string.IsNullOrEmpty(flavor) ? "Void" : flavor;
            string msg = $"{head} column at {activeTableauCapacity - 1}/{activeTableauCapacity} — pure run soon";
            if (ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasClearedDailyToday())
            {
                int streak = ProgressionManager.Instance.GetDailyStreak();
                int hours = DailyChallengeManager.HoursUntilLocalMidnight();
                if (streak > 0 && hours <= 3)
                    msg += $" · {DailyRetentionCopy.DiesInClock(streak)}";
            }
            PlayFeedbackToast.Ensure()?.Show(msg, 1.7f);
            MobileHaptics.Light();
        }
        else if (voidBoard
            && ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasClearedDailyToday())
        {
            int streak = ProgressionManager.Instance.GetDailyStreak();
            int hours = DailyChallengeManager.HoursUntilLocalMidnight();
            if (streak > 0 && hours <= 6)
            {
                string tipId = "void_idle_clock_" + DailyChallengeManager.TodayYmd();
                if (!ProgressionManager.Instance.HasSeenTip(tipId))
                {
                    ProgressionManager.Instance.MarkTipSeen(tipId);
                    string flavor = DailyChallengeManager.DisplayNameForArchetypeId(
                        activeLevel != null ? activeLevel.dailyArchetypeId : null);
                    string head = string.IsNullOrEmpty(flavor) ? "Void" : flavor;
                    PlayFeedbackToast.Ensure()?.Show(
                        $"{head} — {DailyRetentionCopy.DiesInClock(streak)}", 1.65f);
                    MobileHaptics.Light();
                }
            }
        }
        else if (activeLevel != null && activeLevel.isDailyChallenge
            && ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasClearedDailyToday())
        {
            int streak = ProgressionManager.Instance.GetDailyStreak();
            int hours = DailyChallengeManager.HoursUntilLocalMidnight();
            if (streak > 0 && hours <= 3)
            {
                string tipId = "daily_idle_late_" + DailyChallengeManager.TodayYmd();
                if (!ProgressionManager.Instance.HasSeenTip(tipId))
                {
                    ProgressionManager.Instance.MarkTipSeen(tipId);
                    string arch = DailyChallengeManager.DisplayNameForArchetypeId(
                        activeLevel.dailyArchetypeId);
                    string msg = string.IsNullOrEmpty(arch)
                        ? $"{DailyRetentionCopy.DiesInClock(streak)} — one clear saves it"
                        : $"{DailyRetentionCopy.DiesInClock(streak)} — clear {arch}";
                    string voidTease = DailyRetentionCopy.UpcomingVoidTease();
                    // Avoid "dies in Nh · Tight Void tonight" doubling the clock beat on Void day.
                    if (!string.IsNullOrEmpty(voidTease)
                        && voidTease.IndexOf("tonight", System.StringComparison.OrdinalIgnoreCase) < 0)
                        msg += $" · {voidTease}";
                    PlayFeedbackToast.Ensure()?.Show(msg, 1.7f);
                    MobileHaptics.Light();
                }
            }
            else if (nearCap > 0 && activeTableauCapacity > 1 && streak > 0)
            {
                // Cap-pressure archive days: remind the streak while flashing columns.
                string arch = DailyChallengeManager.DisplayNameForArchetypeId(
                    activeLevel.dailyArchetypeId);
                string head = string.IsNullOrEmpty(arch) ? "Column" : arch;
                string msg = $"{head} nearly full · {DailyRetentionCopy.AtRiskClock(streak)}";
                string voidTease = DailyRetentionCopy.UpcomingVoidTease();
                if (!string.IsNullOrEmpty(voidTease)
                    && voidTease.IndexOf("tonight", System.StringComparison.OrdinalIgnoreCase) < 0
                    && hours <= 6)
                    msg += $" · {voidTease}";
                PlayFeedbackToast.Ensure()?.Show(msg, 1.5f);
                MobileHaptics.Light();
            }
            else if (streak > 0 && hours <= 6 && hours > 3)
            {
                // Soft mid-evening whisper once/day — Void-eve / in-Nd without near-cap spam.
                string tipId = "daily_idle_mideve_" + DailyChallengeManager.TodayYmd();
                if (!ProgressionManager.Instance.HasSeenTip(tipId))
                {
                    string voidTease = DailyRetentionCopy.UpcomingVoidTease();
                    if (!string.IsNullOrEmpty(voidTease))
                    {
                        ProgressionManager.Instance.MarkTipSeen(tipId);
                        PlayFeedbackToast.Ensure()?.Show(
                            $"Streak {streak} · {hours}h to midnight · {voidTease}", 1.55f);
                        MobileHaptics.Light();
                    }
                }
            }
        }
        // Soft pop on the waste tip so the playable card reads without a toast
        if (wastePile != null)
        {
            CardDisplay tip = GetTopCard(wastePile);
            tip?.GetComponent<CardMotion>()?.PopSnap(0.38f);
            if (tip != null && tip.cardData != null)
                FlashFoundationOpportunity(tip.cardData);
        }
        // Empty stock + waste: pulse recycle so the reshuffle read isn't buried
        if (stockPile != null && stock != null && stock.Count == 0 && waste != null && waste.Count > 0)
        {
            var stockMotion = stockPile.GetComponent<CardMotion>()
                ?? stockPile.gameObject.AddComponent<CardMotion>();
            stockMotion.PopSnap(0.22f);
            Pile stockVisual = stockPile.GetComponent<Pile>();
            if (stockVisual != null)
            {
                stockVisual.SetHighlight(true, new Color(0.72f, 0.92f, 1f, 0.55f));
                FlashPileHighlight(stockVisual, 1.2f);
            }
        }
        // Also nudge a foundation-ready tableau top so goals stay visible when waste is stuck
        if (tableauPiles != null && foundationPiles != null)
        {
            bool nudged = false;
            for (int i = 0; i < tableauPiles.Length && !nudged; i++)
            {
                CardDisplay top = GetTopCard(tableauPiles[i]);
                if (top == null || top.cardData == null) continue;
                for (int f = 0; f < foundationPiles.Length; f++)
                {
                    if (!foundationPiles[f].gameObject.activeSelf) continue;
                    if (!CanMoveToFoundation(top.cardData, f)) continue;
                    top.GetComponent<CardMotion>()?.PopSnap(0.24f);
                    nudged = true;
                    break;
                }
            }
        }

        // 3. Highlight Stock if nothing else
        stockPile.GetComponent<CardMotion>()?.Shake();

        GameObject hintBtn = GameObject.Find("HintButton");
        if (hintBtn != null)
        {
            var juice = hintBtn.GetComponent<UIButtonJuice>();
            if (juice == null) juice = hintBtn.AddComponent<UIButtonJuice>();
            juice.pulseScaleAmount = 0.14f;
            juice.pulseSpeed = 3.2f;
            juice.SetPulse(true);
        }

        // 4. Soft ability nudge when the board hint has nowhere useful to point.
        TryHintAbilitySpend();
    }

    private float lastAbilityHintTime = -10f;

    private void TryHintAbilitySpend()
    {
        if (AbilitySystem.Instance == null || ProgressionManager.Instance == null) return;
        // Throttle so repeated Hint taps don't spam economy toasts.
        if (Time.unscaledTime - lastAbilityHintTime < 4f) return;
        lastAbilityHintTime = Time.unscaledTime;

        int coins = ProgressionManager.Instance.GetCoins();
        bool hasMystery = AbilitySystem.Instance.HasMysteriesOnBoard();
        bool hasPull = AbilitySystem.Instance.HasLegalPullTargets();

        // Prefer a spend that can actually help right now.
        if (hasMystery && coins >= AbilityEconomy.SightCostDefault)
        {
            PlayFeedbackToast.Ensure()?.Show($"Hint: Sight ({AbilityEconomy.SightCostDefault}) can reveal mysteries", 2.0f);
            return;
        }

        if (hasPull && coins >= AbilityEconomy.PullCostDefault)
        {
            PlayFeedbackToast.Ensure()?.Show($"Hint: Pull ({AbilityEconomy.PullCostDefault}) can tidy legal tops", 2.0f);
            return;
        }

        if (coins >= AbilityEconomy.NebulaCostDefault && !AbilitySystem.Instance.isNebulaActive)
        {
            PlayFeedbackToast.Ensure()?.Show($"Hint: Nebula ({AbilityEconomy.NebulaCostDefault}) buys free stacks to dig", 2.0f);
            return;
        }

        // Near-miss: useful spend is one category clear away.
        if (hasMystery && AbilityEconomy.IsNearMiss(coins, AbilityEconomy.SightCostDefault))
        {
            PlayFeedbackToast.Ensure()?.Show(
                $"Hint: {AbilityEconomy.Shortfall(coins, AbilityEconomy.SightCostDefault)} more for Sight · clear a category (+{AbilityEconomy.CategoryClearDrip})", 2.0f);
            return;
        }

        if (hasPull && AbilityEconomy.IsNearMiss(coins, AbilityEconomy.PullCostDefault))
        {
            PlayFeedbackToast.Ensure()?.Show(
                $"Hint: {AbilityEconomy.Shortfall(coins, AbilityEconomy.PullCostDefault)} more for Pull · clear a category (+{AbilityEconomy.CategoryClearDrip})", 2.0f);
            return;
        }

        if (coins < AbilityEconomy.SightCostDefault)
        {
            int stake = GetCurrentWinStake(out _);
            string tip = stake > 0
                ? $"Hint: clear a category (+{AbilityEconomy.CategoryClearDrip}) or win (stake {stake}c)"
                : $"Hint: clear a category for +{AbilityEconomy.CategoryClearDrip} coin toward abilities";
            PlayFeedbackToast.Ensure()?.Show(tip, 2.0f);
        }
    }

    /// <summary>Pulse columns one card from the height cap. Returns how many columns flashed.</summary>
    public int WarnNearCapacityColumns()
    {
        if (activeTableauCapacity <= 1 || tableauPiles == null || tableaus == null) return 0;
        bool voidBoard = activeLevel != null &&
            (activeLevel.isTheVoid || activeLevel.foundationSlots == 0);
        Color warn = voidBoard
            ? new Color(0.72f, 0.42f, 1f, 0.72f)
            : new Color(1f, 0.55f, 0.28f, 0.62f);
        int flashed = 0;
        for (int i = 0; i < tableauPiles.Length && i < tableaus.Length; i++)
        {
            if (tableaus[i] == null || tableaus[i].Count != activeTableauCapacity - 1) continue;
            Pile pile = tableauPiles[i].GetComponent<Pile>();
            if (pile == null) continue;
            // Void uses violet; campaign uses hotter orange from playability.
            Color color = voidBoard ? warn : new Color(1f, 0.5f, 0.22f, 0.78f);
            pile.SetHighlight(true, color);
            FlashPileHighlight(pile, voidBoard ? 1.35f : 1.5f);
            flashed++;
        }
        return flashed;
    }

    /// <summary>After a stock draw, gold-flash a legal foundation so the opportunity reads.</summary>
    public void FlashFoundationOpportunity(CardData card)
    {
        if (card == null || foundationPiles == null) return;
        for (int i = 0; i < foundationPiles.Length; i++)
        {
            if (!foundationPiles[i].gameObject.activeSelf) continue;
            if (!CanMoveToFoundation(card, i)) continue;
            Pile pile = foundationPiles[i].GetComponent<Pile>();
            if (pile == null) continue;
            pile.SetHighlight(true, new Color(1f, 0.88f, 0.4f, 0.78f));
            FlashPileHighlight(pile, 1.3f);
            break;
        }
    }

    private bool MoveToTableauCheck(CardData cardData, int index, int cardsToPlace = 1)
    {
        return SolitaireRules.CanMoveToTableau(cardData, tableaus[index], currentDeckPool, activeTableauCapacity, cardsToPlace);
    }

    public void NextLevel()
    {
        // Victory panel may want MAP instead of advancing (daily / saga complete)
        if (victoryPanel != null)
        {
            VictoryPanelController ctrl = victoryPanel.GetComponent<VictoryPanelController>();
            if (ctrl != null && ctrl.TryResolveContinue(this))
                return;
        }

        if (levelManager == null)
            return;

        // Daily / custom levels have index < 0 — return to the saga map
        if (levelManager.currentLevelIndex < 0)
        {
            ReturnToMap();
            return;
        }

        int nextIndex = levelManager.currentLevelIndex + 1;
        if (levelManager.levels == null || nextIndex >= levelManager.levels.Count)
        {
            ReturnToMap();
            return;
        }

        levelManager.currentLevelIndex = nextIndex;
        InitializeGame();
    }

    /// <summary>
    /// Leave the board for the saga map (win finale / daily / lose MAP CTA).
    /// </summary>
    public void ReturnToMap()
    {
        VictoryPanelController.OpenSagaMap(this);
    }

    public void RestartRound()
    {
        string fresh = "Fresh deal — same stars";
        if (activeLevel != null && activeLevel.isDailyChallenge)
        {
            string flavor = DailyChallengeManager.DisplayNameForArchetypeId(activeLevel.dailyArchetypeId);
            if (activeLevel.isTheVoid || activeLevel.foundationSlots == 0)
                fresh = string.IsNullOrEmpty(flavor) ? "Fresh Void deal" : $"Fresh {flavor} deal";
            else
                fresh = string.IsNullOrEmpty(flavor) ? "Fresh Archive deal" : $"Fresh {flavor} deal";

            if (ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasClearedDailyToday())
            {
                int streak = ProgressionManager.Instance.GetDailyStreak();
                fresh += DailyRetentionCopy.OpenStreakSuffix(streak);
                string voidTease = DailyRetentionCopy.UpcomingVoidTease();
                if (!string.IsNullOrEmpty(voidTease))
                    fresh += $" · {voidTease}";
                if (streak > 0 && DailyChallengeManager.HoursUntilLocalMidnight() <= 3)
                    MobileHaptics.Light();
            }
        }
        PlayFeedbackToast.Ensure()?.Show(fresh, 1.5f);
        lastStarCount = 3;
        FirstSessionHook.Instance?.NotifyRestart();
        // Daily/custom levels use index -1; keep the same LevelData instead of falling into Free Play
        if (levelManager != null && levelManager.currentLevelIndex < 0 && activeLevel != null)
            InitializeGame(activeLevel);
        else
            InitializeGame();
    }

public void ApplyGlobalTheme(VisualTheme theme)
{
    if (theme == null) return;

    // 1. Board
    GameObject board = GameObject.Find("Board");
    if (board != null)
    {
        UnityEngine.UI.Image img = board.GetComponent<UnityEngine.UI.Image>();
        if (img != null)
        {
            // Clear the static background if we have a parallax one
            Transform parallax = board.transform.Find("ParallaxBackground");
            if (parallax != null)
            {
                img.color = Color.clear;
                Transform farLayer = parallax.Find("FarLayer");
                if (farLayer != null)
                {
                    UnityEngine.UI.Image farImg = farLayer.GetComponent<UnityEngine.UI.Image>();
                    if (farImg != null)
                    {
                        farImg.sprite = theme.boardSprite;
                        farImg.color = theme.boardColor;
                    }
                }
            }
            else
            {
                img.sprite = theme.boardSprite;
                img.color = theme.boardColor;
                img.type = UnityEngine.UI.Image.Type.Tiled;
            }
        }
    }

    // 1.5 Pile Silhouettes
    foreach (var p in UnityEngine.Object.FindObjectsByType<Pile>(FindObjectsInactive.Include))
    {
        if (p.silhouetteImage != null)
        {
            if (p.type == PileType.Foundation) p.silhouetteImage.sprite = theme.foundationSilhouette;
            if (p.type == PileType.Tableau) p.silhouetteImage.sprite = theme.tableauSilhouette;
            if (p.type == PileType.Stock && theme.cardBackSprite != null)
            {
                p.silhouetteImage.sprite = theme.cardBackSprite;
                p.silhouetteImage.color = Color.white;
            }
        }
    }

    // 2. Panels
GameObject canvas = GameObject.Find("Canvas");
    if (canvas != null)
    {
        string[] panelNames = { "VictoryPanel", "GameOverPanel", "MainMenuPanel", "LevelSelectPanel", "JournalPanel", "AbilityBar", "SettingsPanel", "MenuPanel", "CreditsPanel" };
foreach (string pName in panelNames)
        {
            Transform t = canvas.transform.Find(pName);
            if (t != null)
            {
                UnityEngine.UI.Image img = t.GetComponent<UnityEngine.UI.Image>();
                if (img == null) img = t.gameObject.AddComponent<UnityEngine.UI.Image>();
                        
                if (theme.panelSprite != null)
                {
                    img.sprite = theme.panelSprite;
                    img.type = UnityEngine.UI.Image.Type.Sliced;
                    img.color = Color.white;
                }
            }
        }

        // 3. Buttons
        if (theme.buttonSprite != null)
        {
            foreach (UnityEngine.UI.Button btn in canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                UnityEngine.UI.Image img = btn.GetComponent<UnityEngine.UI.Image>();
                if (img == null) img = btn.gameObject.AddComponent<UnityEngine.UI.Image>();
                        
                img.sprite = theme.buttonSprite;
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.color = Color.white;
            }
        }
    }
}

public void UpdateMoveCountText()
{
    AuditCards();

    if (totalCardsText != null)
    {
        int remaining = totalCardsInCurrentGame - completedCardsCount;
        int inStock = stock != null ? stock.Count : 0;
        if (Screen.width > Screen.height)
            totalCardsText.text = $"{remaining}/{totalCardsInCurrentGame} · stock {inStock}";
        else
            totalCardsText.text = $"Cards: {remaining} / {totalCardsInCurrentGame} (Stock: {inStock})";
    }

    int levelIndex = levelManager != null ? levelManager.currentLevelIndex : -2;
    bool isCampaign = levelIndex >= 0;
    int prevBest = (isCampaign && ProgressionManager.Instance != null)
        ? ProgressionManager.Instance.GetStars(levelIndex)
        : 0;
    bool firstClear = !isCampaign || prevBest <= 0;
    string levelName = activeLevel != null ? activeLevel.levelName : null;
    bool bossNode = AbilityEconomy.IsBossLevel(levelName, levelIndex);
    int fullStake = GetCurrentWinStake(out int currentStars);
    string stakeLabel = FormatStakeLabel(currentStars, prevBest, isCampaign, fullStake, bossNode, firstClear);
    int untilStarDrop = MovesUntilStarDrop();
    if (untilStarDrop == 1)
        stakeLabel += " · !!";
    else if (untilStarDrop == 2)
        stakeLabel += " · !";

    if (currentStars < lastStarCount)
    {
        if (moveCountText != null)
        {
            if (moveHudFlashRoutine != null) StopCoroutine(moveHudFlashRoutine);
            moveHudFlashRoutine = StartCoroutine(FlashMoveCountStarBand());
        }
        string grade = currentStars == 2 ? "2★" : "1★";
        int prevStake = AbilityEconomy.WinPayout(lastStarCount, prevBest, isCampaign, bossNode, out _);
        int lost = Mathf.Max(0, prevStake - fullStake);
        string dropMsg = $"{grade} now — stake {fullStake}c{AbilityEconomy.SlipCue(lost)}";
        // Stake drop is urgent so it isn't buried under move feedback.
        PlayFeedbackToast.Ensure()?.Show(dropMsg, 1.7f, urgent: true);
        if (currentStars == 1
            && ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.OneStarFloor))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.OneStarFloor);
            PlayFeedbackToast.Ensure()?.Show(
                $"1★ is the stake floor — finish for {fullStake}c", 2.0f);
        }
        else if (AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive)
        {
            PlayFeedbackToast.Ensure()?.Show(
                "Nebula free stacks still skip the move counter", 1.8f);
        }
        else if (AbilitySystem.Instance != null)
        {
            AbilitySystem.Instance.TryTipNebulaForStake();
        }
    }
    else if (currentStars > lastStarCount)
    {
        // Undo restored a star tier — re-arm 2-move / last-move stake warns.
        stakeWarnedForStars = 0;
        stakeFinalWarnedForStars = 0;
    }
    else if (activeLevel != null && currentStars >= 2)
    {
        // Soft warnings before the next star tier (and coin stake) drops.
        int ceiling = currentStars >= 3 ? activeLevel.threeStarMoves : activeLevel.twoStarMoves;
        int untilDrop = ceiling - moveCount;
        int nextStars = currentStars - 1;
        int nextStake = AbilityEconomy.WinPayout(nextStars, prevBest, isCampaign, bossNode, out _);
        int slip = Mathf.Max(0, fullStake - nextStake);

        if (untilDrop == 2 && stakeWarnedForStars != currentStars)
        {
            stakeWarnedForStars = currentStars;
            if (moveCountText != null)
            {
                if (moveHudFlashRoutine != null) StopCoroutine(moveHudFlashRoutine);
                moveHudFlashRoutine = StartCoroutine(FlashMoveCountAmber());
            }
            PlayFeedbackToast.Ensure()?.Show(
                AbilityEconomy.SlipWarn(2, currentStars, nextStake, slip), 1.8f);
            if (AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive)
            {
                if (ProgressionManager.Instance != null
                    && !ProgressionManager.Instance.HasSeenTip(AbilityTips.NebulaDigStake))
                {
                    ProgressionManager.Instance.MarkTipSeen(AbilityTips.NebulaDigStake);
                    PlayFeedbackToast.Ensure()?.Show(
                        "Nebula free stacks don't tick the stake — dig now", 2.0f);
                }
            }
            else if (slip >= AbilityEconomy.CoinsPerStar && AbilitySystem.Instance != null)
            {
                AbilitySystem.Instance.TryTipNebulaForStake();
            }
        }
        else if (untilDrop == 1 && stakeFinalWarnedForStars != currentStars)
        {
            stakeFinalWarnedForStars = currentStars;
            if (moveCountText != null)
            {
                if (moveHudFlashRoutine != null) StopCoroutine(moveHudFlashRoutine);
                moveHudFlashRoutine = StartCoroutine(FlashMoveCountAmber());
            }
            PlayFeedbackToast.Ensure()?.Show(
                AbilityEconomy.SlipWarn(1, currentStars, nextStake, slip), 1.6f, urgent: true);
            if (AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive)
            {
                PlayFeedbackToast.Ensure()?.Show(
                    "Nebula free stacks still skip the move counter", 1.6f);
            }
            else if (AbilitySystem.Instance != null)
            {
                AbilitySystem.Instance.TryTipNebulaForStake();
            }
        }
    }
    lastStarCount = currentStars;

    if (moveCountText != null)
    {
        // Same star-band vocabulary as victory MoveCount readout (celebration owns copy)
        if (activeLevel != null)
        {
            // Economy stake HUD mid-hand; victory panel keeps CelebrationCopy move readout.
            bool landscape = Screen.width > Screen.height;
            if (landscape)
                moveCountText.text = $"{moveCount}  ·  {currentStars}★  ·  {stakeLabel}";
            else if (currentStars >= 3)
                moveCountText.text = $"Moves: {moveCount}/{activeLevel.threeStarMoves} · {stakeLabel}";
            else if (currentStars == 2)
                moveCountText.text = $"Moves: {moveCount}/{activeLevel.twoStarMoves} · {stakeLabel}";
            else
                moveCountText.text = $"Moves: {moveCount} · {stakeLabel}";
        }
        else
        {
            moveCountText.text = string.Format(CelebrationCopy.MoveFormatFallback, moveCount);
        }
    }

    if (starProgressBar != null && activeLevel != null)
    {
        starProgressBar.UpdateProgress(moveCount, activeLevel.threeStarMoves, activeLevel.twoStarMoves);
    }

    if (currentState is SolitairePlayState)
    {
        CheckGameOver();
    }
}

public void CheckGameOver()
{
    if (currentState is SolitaireWinState || currentState is SolitaireGameOverState) return;

    if (completedCardsCount < totalCardsInCurrentGame && !CheckForPossibleMoves())
    {
        ChangeState(new SolitaireGameOverState(this));
    }
}

public bool CheckForPossibleMoves()
{
    // 1. Stock/Waste check
    if (stock.Count > 0 || waste.Count > 0) return true;

    // 2. Waste Top check
    CardDisplay wasteTop = GetTopCard(wastePile);
    if (wasteTop != null)
    {
        for (int f = 0; f < foundationPiles.Length; f++)
        {
            if (foundationPiles[f].gameObject.activeSelf && CanMoveToFoundation(wasteTop.cardData, f))
                return true;
        }
        for (int t = 0; t < tableauPiles.Length; t++)
        {
            if (MoveToTableauCheck(wasteTop.cardData, t, 1))
                return true;
        }
    }

    // 3. Tableau to Foundation
    for (int i = 0; i < tableauPiles.Length; i++)
    {
        CardDisplay top = GetTopCard(tableauPiles[i]);
        if (top != null)
        {
            for (int f = 0; f < foundationPiles.Length; f++)
            {
                if (foundationPiles[f].gameObject.activeSelf && CanMoveToFoundation(top.cardData, f))
                    return true;
            }
        }
    }

    // 4. Tableau to Tableau (stack-aware capacity)
    for (int i = 0; i < tableauPiles.Length; i++)
    {
        // Find the bottom-most face-up card in this tableau
        CardDisplay bottomFaceUp = null;
        for (int j = 0; j < tableauPiles[i].childCount; j++)
        {
            CardDisplay d = tableauPiles[i].GetChild(j).GetComponent<CardDisplay>();
            if (d != null && d.IsFaceUp)
            {
                bottomFaceUp = d;
                break;
            }
        }

        if (bottomFaceUp == null) continue;

        int stackSize = tableauPiles[i].childCount - bottomFaceUp.transform.GetSiblingIndex();
        for (int k = 0; k < tableauPiles.Length; k++)
        {
            if (i == k) continue;
            if (MoveToTableauCheck(bottomFaceUp.cardData, k, stackSize))
            {
                // Meaningful if it reveals a face-down card or consolidates categories
                int firstFaceUpIndex = bottomFaceUp.transform.GetSiblingIndex();
                if (firstFaceUpIndex > 0) return true;
                if (tableaus[k].Count > 0) return true;
            }
        }
    }

    return false;
}

private IEnumerator FlashMoveCountStarBand()
{
    // Chase-tint flash (celebration owns star-band HUD feedback)
    yield return FlashMoveCountColor(
        CelebrationCopy.StarBandDropFlashColor,
        CelebrationCopy.StarBandDropFlashSeconds,
        CelebrationCopy.StarBandDropFlashScale - 1f);
    moveHudFlashRoutine = null;
}

private IEnumerator FlashMoveCountAmber()
{
    yield return FlashMoveCountColor(new Color(1f, 0.8f, 0.32f, 1f), 0.36f, 0.18f);
    moveHudFlashRoutine = null;
}

private IEnumerator FlashMoveCountColor(Color flash, float duration, float scaleAmp)
{
    if (moveCountText == null) yield break;
    Color originalColor = moveCountText.color;
    moveCountText.color = flash;
    Vector3 originalScale = Vector3.one;
    moveCountText.transform.localScale = originalScale;
    float elapsed = 0f;
    while (elapsed < duration)
    {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.PingPong(elapsed * 6f, 1f);
        moveCountText.transform.localScale = originalScale * (1f + t * scaleAmp);
        yield return null;
    }
    if (moveCountText != null)
    {
        moveCountText.color = originalColor;
        moveCountText.transform.localScale = Vector3.one;
    }
}

public void Undo()
{
    if (solitaireHistory == null || !solitaireHistory.CanUndo)
    {
        PlayFeedbackToast.Ensure()?.Show("Nothing to undo", 1.15f);
        return;
    }
    Vector3 pos = wastePile != null ? wastePile.position : Vector3.zero;
    FeelFeedback.Ensure()?.UndoMove(pos);
    solitaireHistory.Undo();
    // Soft settle so rewind reads as intentional, not a teleport (#3 playability)
    RefreshAllPileLayouts();
    if (wastePile != null)
    {
        CardDisplay top = GetTopCard(wastePile);
        top?.GetComponent<CardMotion>()?.PopSnap(0.2f);
    }
    PlayFeedbackToast.Ensure()?.Show("Undone", 0.7f);
    FirstSessionHook.Instance?.NotifyUndo();
    MarkPlayerInteraction();

    // Lose copy invites HUD Undo — dismiss Game Over and resume play after a successful rewind
    ResumeFromLoseIfNeeded();
}

/// <summary>
/// Lose guidance invites Undo / abilities; dismiss Game Over and return to play when they act.
/// Re-evaluates stuck state so a useless rewind can show an updated lose panel.
/// </summary>
public void ResumeFromLoseIfNeeded()
{
    if (!(currentState is SolitaireGameOverState)) return;
    // Clear gate + bind + copy before hide so mid-gate Restart never lands on a resumed board
    GameOverPanelController.DismissIfShowing(gameOverPanel);
    // Celebration egress hygiene (lose panel may have cleared particles on show; keep board clean)
    VictoryPanelController.StopWinParticles(this);
    // Victory overlay must not linger under resume-from-lose (mutual exclusion)
    if (victoryPanel != null) victoryPanel.SetActive(false);
    ChangeState(new SolitairePlayState(this));
    UpdateMoveCountText();
    // Soft HUD pulse only when still in play — skip if CheckGameOver immediately re-showed lose
    if (currentState is SolitairePlayState && moveCountText != null)
    {
        if (moveHudFlashRoutine != null) StopCoroutine(moveHudFlashRoutine);
        moveHudFlashRoutine = StartCoroutine(FlashResumeFromLoseHud());
    }
}

private IEnumerator FlashResumeFromLoseHud()
{
    if (moveCountText == null) yield break;
    // Abort if lose re-appeared mid-frame after CheckGameOver
    if (!(currentState is SolitairePlayState))
    {
        moveHudFlashRoutine = null;
        yield break;
    }
    Color originalColor = moveCountText.color;
    // Reset any mid-band-flash scale so resume pulse always starts clean
    moveCountText.transform.localScale = Vector3.one;
    moveCountText.color = CelebrationCopy.ResumeFromLoseHudFlashColor;
    moveCountText.transform.localScale = Vector3.one * CelebrationCopy.ResumeFromLoseHudFlashScale;
    yield return new WaitForSeconds(CelebrationCopy.ResumeFromLoseHudFlashSeconds);
    if (moveCountText != null)
        moveCountText.transform.localScale = Vector3.one;
    if (moveCountText == null || !(currentState is SolitairePlayState))
    {
        // Scale already reset; skip color restore so a fresh lose panel keeps its own tint
        moveHudFlashRoutine = null;
        yield break;
    }
    moveCountText.color = originalColor;
    moveHudFlashRoutine = null;
}

public CardDisplay FindCardDisplay(CardData data)
{
    if (CardRegistry.Instance != null)
    {
        foreach (var display in CardRegistry.Instance.GetAllCards())
        {
            if (display.cardData == data) return display;
        }
    }
    else
    {
        foreach (CardDisplay display in UnityEngine.Object.FindObjectsByType<CardDisplay>(FindObjectsInactive.Include))
        {
            if (display.cardData == data) return display;
        }
    }
    return null;
}

public Transform GetPileTransform(PileType type, int index)
{
    switch (type)
    {
        case PileType.Stock: return stockPile;
        case PileType.Waste: return wastePile;
        case PileType.Foundation: return foundationPiles[index];
        case PileType.Tableau: return tableauPiles[index];
        default: return null;
    }
}

public List<CardData> GetPileList(PileType type, int index)
{
    switch (type)
    {
        case PileType.Stock: return stock;
        case PileType.Waste: return waste;
        case PileType.Foundation: return foundations[index];
        case PileType.Tableau: return tableaus[index];
        default: return null;
    }
}

internal float GetVerticalSpacing(int cardCount, float containerHeight)
{
    if (cardCount <= 1) return baseCardSpacing;

    float cardHeight = 210f;
    if (cardPrefab != null)
    {
        RectTransform rt = cardPrefab.GetComponent<RectTransform>();
        if (rt != null) cardHeight = rt.rect.height;
    }

    // Prefer readable stagger; only compress toward min when the stack is tall vs available height.
    float height = containerHeight > 1f ? containerHeight : 500f;
    float pad = bottomPadding;
    if (Screen.width > Screen.height) pad = Mathf.Max(12f, bottomPadding * 0.55f);
    else pad = Mathf.Max(pad, portraitBottomPadding);

    float availableHeight = Mathf.Max(cardHeight * 0.35f, height - cardHeight - pad);
    float spacing = availableHeight / (cardCount - 1);

    float floor = minCardSpacing;
    // Landscape phones: keep a higher floor so ranks stay glanceable under chrome
    if (Screen.width > Screen.height)
        floor = Mathf.Max(floor, 54f);
    // Short stacks: don't crush the only cards you can see
    if (cardCount <= 3)
        floor = Mathf.Max(floor, baseCardSpacing * 0.68f);
    else if (cardCount <= 5)
        floor = Mathf.Max(floor, baseCardSpacing * 0.52f);
    else if (cardCount <= 7)
        floor = Mathf.Max(floor, baseCardSpacing * 0.42f);
    else
        floor = Mathf.Max(floor, baseCardSpacing * 0.32f);

    return Mathf.Clamp(spacing, floor, baseCardSpacing);
}

internal float GetWasteFanSpacing()
{
    float fan = wasteFanSpacing;
    if (cardPrefab != null)
    {
        RectTransform rt = cardPrefab.GetComponent<RectTransform>();
        if (rt != null && rt.rect.width > 1f)
            fan = Mathf.Max(fan * 0.55f, Mathf.Clamp(rt.rect.width * 0.22f, 28f, 52f));
    }
    if (Screen.width > Screen.height)
        fan = Mathf.Clamp(Mathf.Max(fan, 72f), 72f, 148f);
    else
        fan = Mathf.Clamp(fan, 36f, 66f);
    return fan;
}

public void FlashPileHighlight(Pile pile, float seconds)
    {
        if (pile == null) return;
        StartCoroutine(FlashPileHighlightRoutine(pile, seconds));
    }

    private System.Collections.IEnumerator FlashPileHighlightRoutine(Pile pile, float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (pile != null) pile.SetHighlight(false);
    }

public void RefreshPileVisuals(PileType type, int index)
    {
        Transform pileTransform = GetPileTransform(type, index);
        if (pileTransform == null) return;

        int totalCards = 0;
        foreach (Transform t in pileTransform) if (t.GetComponent<CardDisplay>() != null) totalCards++;

        float tableauSpacing = (type == PileType.Tableau) ? GetVerticalSpacing(totalCards, tableausContainer.rect.height) : 0;

        int cardIndex = 0;
        foreach (Transform child in pileTransform)
        {
            if (child.GetComponent<CardDisplay>() == null)
            {
                if (child.name != "Aura") child.localPosition = Vector3.zero;
                continue;
            }
            
            if (type == PileType.Tableau)
            {
                child.localPosition = new Vector3(0, -cardIndex * tableauSpacing, 0);
            }
            else if (type == PileType.Waste)
            {
                int fanStartIndex = Mathf.Max(0, totalCards - 3);
                int fanRelativeIndex = Mathf.Max(0, cardIndex - fanStartIndex);
                // Mild lift so the playable tip reads without looking orphaned mid-board
                bool topOfFan = cardIndex == totalCards - 1;
                float tipLift = Screen.width > Screen.height ? 12f : 8f;
                Vector3 fanPos = new Vector3(fanRelativeIndex * GetWasteFanSpacing(), topOfFan ? tipLift : 0f, 0);
                // Older fan cards slide into place; newest stays instant so DrawStock can read its target
                CardMotion wasteMotion = child.GetComponent<CardMotion>();
                bool isNewest = cardIndex == totalCards - 1;
                if (!isNewest && Application.isPlaying && wasteMotion != null && !wasteMotion.IsMoving
                    && (child.localPosition - fanPos).sqrMagnitude > 0.25f)
                {
                    wasteMotion.MoveTo(fanPos, 0.1f, null, Quaternion.identity, Vector3.one);
                }
                else if (wasteMotion == null || !wasteMotion.IsMoving || isNewest)
                {
                    child.localPosition = fanPos;
                }
            }
            else if (type == PileType.Foundation)
            {
                // Micro stack depth so foundation progress reads without covering ranks
                    float depth = Mathf.Min(cardIndex, 8) * 9.0f;
                Vector3 depthPos = new Vector3(depth * 0.5f, depth * 0.42f, 0f);
                CardMotion foundationMotion = child.GetComponent<CardMotion>();
                if (foundationMotion == null || !foundationMotion.IsMoving)
                    child.localPosition = depthPos;
            }
            else
            {
                child.localPosition = Vector3.zero;
            }
            cardIndex++;
        }
    }

public void AuditCards()
{
    if (totalCardsInCurrentGame <= 0) return;

    int stockCount = stock.Count;
    int wasteCount = waste.Count;
    int tableauCount = 0;
    if (tableaus != null) foreach (var t in tableaus) tableauCount += t.Count;
    int foundationCount = 0;
    if (foundations != null) foreach (var f in foundations) foundationCount += f.Count;
    int completed = completedCardsCount;

    int totalFound = stockCount + wasteCount + tableauCount + foundationCount + completed;
    
    if (totalFound != totalCardsInCurrentGame)
    {
        ShipLog.Error($"[Card Audit] MISMATCH! Expected {totalCardsInCurrentGame}, Found {totalFound}. " +
                      $"S:{stockCount}, W:{wasteCount}, T:{tableauCount}, F:{foundationCount}, C:{completed}");
        
        // Detailed category breakdown
        Dictionary<CardCategory, List<int>> ranksFound = new Dictionary<CardCategory, List<int>>();
        void AddToFound(List<CardData> list) { 
            foreach(var c in list) { 
                if(!ranksFound.ContainsKey(c.category)) ranksFound[c.category] = new List<int>(); 
                ranksFound[c.category].Add(c.rank); 
            } 
        }
        
        AddToFound(stock); AddToFound(waste);
        if(tableaus!=null) foreach(var t in tableaus) AddToFound(t);
        if(foundations!=null) foreach(var f in foundations) AddToFound(f);
        
        foreach(var kvp in activeCategorySizes)
        {
            List<int> foundRanks = ranksFound.ContainsKey(kvp.Key) ? ranksFound[kvp.Key] : new List<int>();
            foundRanks.Sort();
            
            ShipLog.Info($"[Card Audit] Category {kvp.Key}: {foundRanks.Count} cards in play. Target: {kvp.Value}.");
            ShipLog.Info($"[Card Audit]   Ranks in play: {string.Join(", ", foundRanks)}");
            
            // Identify specific missing ranks
            for (int r = 1; r <= kvp.Value; r++)
            {
                if (!foundRanks.Contains(r))
                {
                    // Note: If completedCardsCount is > 0, we don't know which ranks were completed, 
                    // so we only log if it's suspicious.
                    if (completedCardsCount == 0)
                        ShipLog.Error($"[Card Audit] MISSING: {kvp.Key} Rank {r} is completely missing from all piles!");
                }
            }
        }
    }

    // Check for stuck piles
    for (int i = 0; i < foundations.Length; i++)
    {
        CardCategory? cat = foundationCategories[i];
        if (cat.HasValue)
        {
            int required = 0;
            if (activeCategorySizes.TryGetValue(cat.Value, out required))
            {
                if (foundations[i].Count == required)
                {
                    ShipLog.Warn($"[Card Audit] Foundation {i} ({cat.Value}) is FULL ({required}/{required}) but not completed. Forcing completion check.");
                    InternalCheckCategoryCompletion(i);
                }
            }
        }
    }
}
}
