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
    public float minCardSpacing = 17f;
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
    /// <summary>Bumped to cancel in-flight category cleanup visuals so Undo cannot race hide callbacks.</summary>
    private int visualCleanupEpoch = 0;

    /// <summary>When set, Unity RNG is restored on entering play (after deal) so Daily seed does not leak.</summary>
    internal bool pendingRngRestore;
    internal UnityEngine.Random.State rngStateToRestore;

    private ISolitaireState currentState;
    /// <summary>When true, UpdateMoveCountText skips lose check so anomalies can run first.</summary>
    internal bool deferGameOverCheck;

    public void RequestRngRestoreAfterDeal(UnityEngine.Random.State previousState)
    {
        pendingRngRestore = true;
        rngStateToRestore = previousState;
    }

    internal void ApplyPendingRngRestore()
    {
        if (!pendingRngRestore) return;
        UnityEngine.Random.state = rngStateToRestore;
        pendingRngRestore = false;
    }

    void Awake()
    {
        levelManager = GetComponent<SolitaireLevelManager>();
        if (victoryPanel != null) victoryPanel.SetActive(false);
        lastLayoutScreen = new Vector2Int(Screen.width, Screen.height);
        lastLayoutOrient = Screen.width >= Screen.height ? 1 : -1;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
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

    /// <summary>True only while the player may draw/drag/undo (not during deal, win, or game-over).</summary>
    /// <summary>Play input only — blocked during deal/win/lose and stock recycle animations.</summary>
    public bool IsPlayInputAllowed => currentState is SolitairePlayState && !isResetting;

    public bool IsInWinState => currentState is SolitaireWinState;

    public void InitializeGame(LevelData customLevel = null)
    {
        ChangeState(new SolitaireInitState(this, customLevel));
    }

    internal IEnumerator InternalDealRoutine()
    {
        float dealContainerHeight = tableausContainer != null ? tableausContainer.rect.height : 800f;
        for (int i = 0; i < 7; i++)
        {
            if (tableaus == null || i >= tableaus.Length || tableaus[i] == null) continue;
            float spacing = GetVerticalSpacing(tableaus[i].Count, dealContainerHeight);
            if (tableauPiles == null || i >= tableauPiles.Length || tableauPiles[i] == null)
                continue;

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
                    cardObj = cardPrefab != null ? Instantiate(cardPrefab, stockPile) : null;
                }
                if (cardObj == null) continue;

                cardObj.transform.localPosition = Vector3.zero;
                cardObj.transform.localScale = Vector3.zero; // Start small
                cardObj.transform.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(-20f, 20f));

                CardDisplay display = cardObj.GetComponent<CardDisplay>();
                if (display == null)
                {
                    if (CardPool.Instance != null) CardPool.Instance.ReturnCard(cardObj);
                    else if (Application.isPlaying) Destroy(cardObj);
                    continue;
                }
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
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCardFlick();
                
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
        InvalidateVisualCleanups();
        // Do not clear pendingRngRestore here — InitializeGame → ClearBoard runs before deal/play,
        // and Daily restore must survive until SolitairePlayState.Enter.

        // Always include inactive: cleanup/win hide via SetActive(false) unregisters from CardRegistry
        List<CardDisplay> allCards = new List<CardDisplay>();
        allCards.AddRange(UnityEngine.Object.FindObjectsByType<CardDisplay>(FindObjectsInactive.Include));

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
    }

    public void SetupPileComponents(int slotLimit)
    {
        if (stockPile != null)
        {
            if (stockPile.GetComponent<Pile>() == null) stockPile.gameObject.AddComponent<Pile>().type = PileType.Stock;
            UnityEngine.UI.Button btn = stockPile.GetComponent<UnityEngine.UI.Button>();
            if (btn == null) btn = stockPile.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OnStockClicked);
        }

        if (wastePile != null && wastePile.GetComponent<Pile>() == null)
            wastePile.gameObject.AddComponent<Pile>().type = PileType.Waste;

        if (foundationPiles != null)
        {
            for (int i = 0; i < foundationPiles.Length; i++)
            {
                if (foundationPiles[i] == null) continue;
                bool isActive = i < slotLimit;
                foundationPiles[i].gameObject.SetActive(isActive);
                if (isActive)
                {
                    Pile p = foundationPiles[i].GetComponent<Pile>();
                    if (p == null) p = foundationPiles[i].gameObject.AddComponent<Pile>();
                    p.type = PileType.Foundation; p.index = i;

                    // Initial Locking (clamp so Void/0-slot levels cannot invert the range)
                    int lockStart = Mathf.Max(0, slotLimit - Mathf.Max(0, activeLockedSlots));
                    if (i >= lockStart)
                        p.SetLocked(true);
                    else
                        p.SetLocked(false);
                }
            }
        }

        if (tableauPiles != null)
        {
            for (int i = 0; i < tableauPiles.Length; i++)
            {
                if (tableauPiles[i] == null) continue;
                // Always refresh type/index (mirrors foundations) — stale scene indices desync drag/drop lists
                Pile p = tableauPiles[i].GetComponent<Pile>();
                if (p == null) p = tableauPiles[i].gameObject.AddComponent<Pile>();
                p.type = PileType.Tableau;
                p.index = i;
            }
        }

        // Add visual highlights to all piles
        SetupHighlightVisuals();
    }

    public void SetupHighlightVisuals()
{
        List<Transform> allPiles = new List<Transform>();
        if (stockPile != null) allPiles.Add(stockPile);
        if (wastePile != null) allPiles.Add(wastePile);
        if (foundationPiles != null) allPiles.AddRange(foundationPiles);
        if (tableauPiles != null) allPiles.AddRange(tableauPiles);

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

        // Foundations read gold (goal); only single-card drops; skip source pile
        if (cardsToPlace <= 1)
        {
            for (int i = 0; i < foundationPiles.Length; i++)
            {
                if (sourcePile != null && sourcePile.type == PileType.Foundation && sourcePile.index == i)
                    continue;
                if (foundationPiles[i] != null && foundationPiles[i].gameObject.activeSelf && CanMoveToFoundation(cardData, i))
                    foundationPiles[i].GetComponent<Pile>()?.SetHighlight(true, foundationColor);
            }
        }

        for (int i = 0; i < tableauPiles.Length; i++)
        {
            if (sourcePile != null && sourcePile.type == PileType.Tableau && sourcePile.index == i)
                continue;
            if (tableauPiles[i] == null) continue;
            if (MoveToTableauCheck(cardData, i, cardsToPlace))
                tableauPiles[i].GetComponent<Pile>()?.SetHighlight(true, tableauColor);
        }
    }

    public void ClearHighlights()
    {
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

    public void TryAutoMove(GameObject cardObj, Transform originalParent)
    {
        if (!IsPlayInputAllowed || cardObj == null) return;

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
        if (stackData.Count == 1 && foundationPiles != null)
        {
            for (int i = 0; i < foundationPiles.Length; i++)
            {
                if (foundationPiles[i] == null || !foundationPiles[i].gameObject.activeSelf) continue;
                if (CanMoveToFoundation(cardData, i))
                {
                    Pile targetPile = foundationPiles[i].GetComponent<Pile>();
                    if (targetPile == null) continue;
                    // Double-tap auto-foundation should feel intentional
                    cardObj.GetComponent<CardMotion>()?.PopSnap(0.28f);
                    ExecuteMoveWithAnomaly(stackData, sourcePile, targetPile, display, cardData, false);
                    return;
                }
            }
        }

        // 2. Prefer tableau moves that reveal a buried card, then any legal park
        if (tableauPiles == null) return;
        int revealTarget = -1;
        int anyTarget = -1;
        for (int i = 0; i < tableauPiles.Length; i++)
        {
            if (tableauPiles[i] == null) continue;
            if (sourcePile.type == PileType.Tableau && sourcePile.index == i) continue;
            if (!MoveToTableauCheck(cardData, i, stackData.Count)) continue;
            anyTarget = i;
            if (sourcePile.type == PileType.Tableau && sourcePile.index >= 0 && tableaus != null && sourcePile.index < tableaus.Length)
            {
                var col = tableaus[sourcePile.index];
                if (col == null) continue;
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
        if (pick >= 0 && tableauPiles[pick] != null)
        {
            Pile targetPile = tableauPiles[pick].GetComponent<Pile>();
            if (targetPile == null) return;
            cardObj.GetComponent<CardMotion>()?.PopSnap(0.18f);
            ExecuteMoveWithAnomaly(stackData, sourcePile, targetPile, display, cardData, true);
            return;
        }
        
        // No valid move: juice feedback + short tip so double-tap isn't a silent reject
        cardObj.GetComponent<CardMotion>()?.Shake();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
        PlayFeedbackToast.Ensure()?.Show("No auto-move — drag or draw", 1.25f);
    }

    private bool CanMoveToFoundation(CardData cardData, int index)
    {
        if (foundationPiles == null || index < 0 || index >= foundationPiles.Length) return false;
        if (foundationPiles[index] == null || foundations == null || index >= foundations.Length) return false;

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
            solitaireHistory.PushAndExecute(new ResetStockCommand(this));
            resetStockCoroutine = StartCoroutine(ResetStockRoutine());
        }
        else
        {
            // Dead click — soft reject so the stock doesn't feel broken
            stockPile?.GetComponent<CardMotion>()?.Shake();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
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
                cardObj = cardPrefab != null ? Instantiate(cardPrefab, wastePile) : null;
            if (cardObj == null) continue;

            CardDisplay display = cardObj.GetComponent<CardDisplay>();
            if (display == null) continue;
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
        if (!IsPlayInputAllowed || cardObj == null || target == null) return false;

        CardDisplay cardDisplay = cardObj.GetComponent<CardDisplay>();
        if (cardDisplay == null) return false;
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

        if (success)
        {
            ExecuteMoveWithAnomaly(stackData, sourcePile, targetPile, cardDisplay, cardData, targetPile.type == PileType.Tableau);
        }
        return success;
    }

    /// <summary>Run move accounting before anomaly side-effects would be lost to a premature Game Over.</summary>
    private void ExecuteMoveWithAnomaly(List<CardData> stackData, Pile sourcePile, Pile targetPile, CardDisplay display, CardData cardData, bool offset)
    {
        deferGameOverCheck = true;
        try
        {
            solitaireHistory.PushAndExecute(new MoveCardCommand(this, stackData, sourcePile, targetPile, offset));
        }
        finally
        {
            deferGameOverCheck = false;
        }

        lastMovedCard = cardData;
        if (cardData != null && cardData.anomaly != AnomalyType.None && AnomalySystem.Instance != null && display != null)
            AnomalySystem.Instance.TriggerAnomaly(cardData.anomaly, this, display, targetPile);

        CheckGameOver();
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
        return levelManager != null && levelManager.IsDifferentColorGroup(cat1, cat2);
    }

    public void CheckAllCompletions()
    {
        if (foundationPiles != null)
        {
            for (int i = 0; i < foundationPiles.Length; i++) InternalCheckCategoryCompletion(i);
        }
        if (tableauPiles != null)
        {
            for (int i = 0; i < tableauPiles.Length; i++) CheckTableauCompletion(i);
        }
        
        // Always check win condition after completions to ensure any state change triggers it
        CheckWinCondition();
    }

    internal void InternalCheckCategoryCompletion(int index)
    {
        if (foundationCategories == null || foundations == null) return;
        if (index < 0 || index >= foundations.Length) return;
        if (foundationPiles == null || index >= foundationPiles.Length || foundationPiles[index] == null) return;

        CardCategory? cat = foundationCategories[index];
        List<CardData> foundation = foundations[index];
        if (foundation == null) return;
        
        // Update Milestone Aura
        Pile p = foundationPiles[index].GetComponent<Pile>();
        if (p != null)
        {
            if (cat == null)
            {
                p.UpdateFoundationAura(0, 1, Color.white);
            }
            else if (activeCategorySizes != null && activeCategorySizes.TryGetValue(cat.Value, out int targetSize))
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

        if (cat == null || activeCategorySizes == null) return;
        
        int targetSizeFinal = 0;
        if (activeCategorySizes.TryGetValue(cat.Value, out targetSizeFinal))
        {
            if (targetSizeFinal <= 0) return;
            if (foundation.Count >= targetSizeFinal)
            {
ShipLog.Info($"[Completion] Foundation {index} completed category {cat.Value} ({foundation.Count}/{targetSizeFinal})!");

                if (CollectionManager.Instance != null)
                {
                    foreach (var card in foundation) CollectionManager.Instance.DiscoverFact(card.fact);
                }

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
                    else if (completedPile != null)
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
                    else
                    {
                        foreach (var card in cardsToMove)
                            if (card != null) card.gameObject.SetActive(false);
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
                if (foundationPiles != null)
                {
                    for (int i = 0; i < foundationPiles.Length; i++)
                    {
                        if (foundationPiles[i] == null) continue;
                        Pile lockedPile = foundationPiles[i].GetComponent<Pile>();
                        if (lockedPile != null && lockedPile.isLocked)
                        {
                            lockedPile.SetLocked(false);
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
    }

    private void CheckTableauCompletion(int index)
    {
        if (tableaus == null || index < 0 || index >= tableaus.Length) return;
        if (tableauPiles == null || index >= tableauPiles.Length || tableauPiles[index] == null) return;

        List<CardData> tableau = tableaus[index];
        if (tableau == null || tableau.Count == 0) return;

        CardCategory cat = tableau[0].category;
        int requiredSize = 0;
        if (!activeCategorySizes.TryGetValue(cat, out requiredSize)) return;

        // Must match solver: exact full set, every card same category (no Nebula leftovers wiped)
        if (requiredSize <= 0 || tableau.Count != requiredSize) return;

        for (int i = 0; i < tableau.Count; i++)
        {
            if (tableau[i].category != cat)
                return;
        }

        ShipLog.Info($"[Completion] Tableau {index} completed category {cat}!");

        if (CollectionManager.Instance != null)
        {
            foreach (var card in tableau) CollectionManager.Instance.DiscoverFact(card.fact);
        }

        completedCardsCount += tableau.Count;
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
            else if (completedPile != null)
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
            else
            {
                foreach (var card in cardsToMove)
                    if (card != null) card.gameObject.SetActive(false);
            }
        }

        tableau.Clear();

        if (categoryParticles != null)
        {
            categoryParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            categoryParticles.transform.position = tableauPiles[index].position;
            categoryParticles.Play();
        }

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

        // Unlock next locked foundation (matches solver / foundation clears)
        if (foundationPiles != null)
        {
            for (int i = 0; i < foundationPiles.Length; i++)
            {
                if (foundationPiles[i] == null) continue;
                Pile lockedPile = foundationPiles[i].GetComponent<Pile>();
                if (lockedPile != null && lockedPile.isLocked)
                {
                    lockedPile.SetLocked(false);
                    lockedPile.SetHighlight(true, new Color(0.88f, 1f, 0.58f, 0.88f));
                    FlashPileHighlight(lockedPile, 1.7f);
                    var unlockMotion = lockedPile.GetComponent<CardMotion>()
                        ?? lockedPile.gameObject.AddComponent<CardMotion>();
                    unlockMotion.PopSnap(0.82f);
                    PlayFeedbackToast.Ensure()?.Show("Foundation unlocked!", 1.9f);
                    ShipLog.Info($"[Unlocking] Foundation Slot {i} unlocked by tableau completion!");
                    break;
                }
            }
        }
    }

    private IEnumerator DelayedMoveToCompleted(CardMotion cm, float delay)
    {
        int epoch = visualCleanupEpoch;
        yield return new WaitForSeconds(delay);
        if (epoch != visualCleanupEpoch) yield break;
        if (cm != null && cm.gameObject.activeInHierarchy)
        {
            cm.MoveTo(Vector3.zero, 0.34f, () => {
                if (epoch != visualCleanupEpoch) return;
                if (cm != null) cm.gameObject.SetActive(false); // Hide after reaching
            }, Quaternion.identity, Vector3.one);
        }
    }

    /// <summary>Stops category cleanup animations so Undo/ClearBoard cannot race hide callbacks.</summary>
    public void InvalidateVisualCleanups()
    {
        visualCleanupEpoch++;
        if (CelestialVFXManager.Instance != null)
            CelestialVFXManager.Instance.CancelCleanupEffects();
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

    internal int lastStarCount = 3;

    public void ShowVictoryUI(int stars, int coinsEarned, string dailySummary = null)
    {
        if (victoryPanel == null) return;
        victoryPanel.SetActive(true);
        LandscapePanelFit.EnsureOn(victoryPanel);
        
        // Move Count Rolling Animation
        MoveCountRoller roller = victoryPanel.GetComponentInChildren<MoveCountRoller>(true);
        if (roller != null)
        {
            roller.RollTo(moveCount);
        }
        else
        {
            TMPro.TextMeshProUGUI moveText = victoryPanel.transform.Find("MoveCountText")?.GetComponent<TMPro.TextMeshProUGUI>();
            if (moveText != null) moveText.text = $"MOVES: {moveCount}";
        }

        // Coin Display
        Transform coinGroup = victoryPanel.transform.Find("CoinsEarnedText");
        if (coinGroup != null)
        {
            TMPro.TextMeshProUGUI coinText = coinGroup.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (coinText != null)
            {
                coinText.text = $"+{coinsEarned}";
                StartCoroutine(PopVictoryCoin(coinText.transform));
            }
        }

        // Star Ignition Animation
        VictoryStarIgnition ignition = victoryPanel.GetComponentInChildren<VictoryStarIgnition>(true);
        if (ignition != null)
        {
            ignition.IgniteStars(stars);
        }

        string starLine = stars >= 3 ? "Perfect clear — 3★!" : (stars == 2 ? "Solid clear — 2★" : "Cleared — 1★");
        PlayFeedbackToast.Ensure()?.Show($"{starLine}  ·  +{coinsEarned} coins", 2.65f);
        if (stars >= 3)
        {
            if (CelestialJuiceManager.Instance != null) CelestialJuiceManager.Instance.PulseBloom(3.95f, 0.56f);
            if (ScreenShake.Instance != null) ScreenShake.Instance.Shake(0.22f, 0.15f);
            MobileHaptics.Light();
        }

        // One-more-level hook: label Next with the upcoming node when campaign continues
        Transform nlBtn = victoryPanel.transform.Find("NextLevelButton");
        if (nlBtn != null && levelManager != null && levelManager.currentLevelIndex >= 0)
        {
            int nextIdx = levelManager.currentLevelIndex + 1;
            var label = nlBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (label != null)
            {
                if (nextIdx < levelManager.levels.Count && levelManager.levels[nextIdx] != null)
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
                    label.text = "MAP";
            }

            // Soft pulse so the continue CTA reads as the victory climax
            var juice = nlBtn.GetComponent<UIButtonJuice>();
            if (juice == null) juice = nlBtn.gameObject.AddComponent<UIButtonJuice>();
            juice.pulseScaleAmount = 0.505f;
            juice.pulseSpeed = 6.85f;
            juice.SetPulse(true);
        }

        if (!string.IsNullOrEmpty(dailySummary))
            PlayFeedbackToast.Ensure()?.Show(dailySummary, 4.2f);
    }

    private CardDisplay GetTopCard(Transform pile)
    {
        if (pile == null) return null;
        for (int i = pile.childCount - 1; i >= 0; i--)
        {
            CardDisplay display = pile.GetChild(i).GetComponent<CardDisplay>();
            if (display != null) return display;
        }
        return null;
    }

    public void ShowHint(bool quiet = false)
    {
        if (!IsPlayInputAllowed || CardDraggable.IsAnyDragging) return;
        if (tableauPiles == null || foundationPiles == null) return;

        float hold = quiet ? 3.4f : 1.9f;
        // 1. Foundation: waste first (recent draw), then tableau tops
        if (TryHintFoundation(GetTopCard(wastePile), hold)) return;

        for (int i = 0; i < tableauPiles.Length; i++)
        {
            if (tableauPiles[i] == null) continue;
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
        GameObject hintBtn = GameObject.Find("HintButton");
        if (hintBtn != null)
        {
            var juice = hintBtn.GetComponent<UIButtonJuice>();
            if (juice == null) juice = hintBtn.AddComponent<UIButtonJuice>();
            juice.pulseScaleAmount = 0.14f;
            juice.pulseSpeed = 3.2f;
            juice.SetPulse(true);
        }
        else if (stockPile != null)
        {
            stockPile.GetComponent<CardMotion>()?.Shake();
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
            if (tableauPiles[i] == null) continue;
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
            if (foundationPiles[i] == null || !foundationPiles[i].gameObject.activeSelf) continue;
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
        if (tableaus == null || index < 0 || index >= tableaus.Length || tableaus[index] == null)
            return false;
        return SolitaireRules.CanMoveToTableau(cardData, tableaus[index], currentDeckPool, activeTableauCapacity, cardsToPlace);
    }

    public void NextLevel()
    {
        if (levelManager == null) return;

        // Daily / custom runs: send player back to menu instead of free-play index 0
        if (levelManager.currentLevelIndex < 0)
        {
            var menu = Object.FindAnyObjectByType<MainMenuManager>();
            if (menu != null) { menu.BackToMainMenu(); return; }
        }

        levelManager.currentLevelIndex++;
        int levelCount = levelManager.levels != null ? levelManager.levels.Count : 0;
        if (levelCount <= 0 || levelManager.currentLevelIndex >= levelCount)
        {
            var menu = Object.FindAnyObjectByType<MainMenuManager>();
            if (menu != null)
            {
                PlayFeedbackToast.Ensure()?.Show("Campaign complete — browse the map for stars!", 3.2f);
                menu.BackToMainMenu();
                return;
            }
            levelManager.currentLevelIndex = 0;
        }
        InitializeGame();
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
        string[] panelNames = { "VictoryPanel", "MainMenuPanel", "LevelSelectPanel", "JournalPanel", "AbilityBar", "SettingsPanel", "MenuPanel", "CreditsPanel" };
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

    int currentStars = 3;
    if (activeLevel != null)
    {
        if (moveCount <= activeLevel.threeStarMoves) currentStars = 3;
        else if (moveCount <= activeLevel.twoStarMoves) currentStars = 2;
        else currentStars = 1;
    }

    if (currentStars < lastStarCount)
    {
        if (moveCountText != null) StartCoroutine(FlashMoveCountRed());
        if (currentState is SolitairePlayState)
        {
            string msg = currentStars == 2 ? "3★ slipped — still chasing 2★" : "2★ slipped — finish strong for 1★";
            PlayFeedbackToast.Ensure()?.Show(msg, 1.55f);
        }
    }
    else if (currentState is SolitairePlayState && activeLevel != null && currentStars == 3)
    {
        int slack = activeLevel.threeStarMoves - moveCount;
        if (slack == 2)
        {
            PlayFeedbackToast.Ensure()?.Show("3★ on the line — two moves of slack", 1.55f);
            if (moveCountText != null) StartCoroutine(FlashMoveCountAmber());
        }
        else if (slack == 1)
        {
            PlayFeedbackToast.Ensure()?.Show("Last move for 3★", 1.4f);
            if (moveCountText != null) StartCoroutine(FlashMoveCountAmber());
        }
    }
    lastStarCount = currentStars;

    if (moveCountText != null)
    {
        if (activeLevel != null)
        {
            bool landscape = Screen.width > Screen.height;
            // Landscape: compact so the header band stays thin; show live star tier
            if (landscape)
                moveCountText.text = $"{moveCount}  ·  {currentStars}★  ·  3★{activeLevel.threeStarMoves}  2★{activeLevel.twoStarMoves}";
            else
                moveCountText.text = $"Moves: {moveCount}  ·  3★≤{activeLevel.threeStarMoves}  2★≤{activeLevel.twoStarMoves}";
        }
        else
        {
            moveCountText.text = $"Moves: {moveCount}";
        }
    }

    if (starProgressBar != null && activeLevel != null)
    {
        starProgressBar.UpdateProgress(moveCount, activeLevel.threeStarMoves, activeLevel.twoStarMoves);
    }

    if (!deferGameOverCheck && currentState is SolitairePlayState)
    {
        CheckGameOver();
    }
}

public void CheckGameOver()
{
    if (currentState is SolitaireWinState || currentState is SolitaireGameOverState) return;

    // Empty/broken Daily (0 cards) never wins and never loses without this guard
    if (totalCardsInCurrentGame <= 0)
    {
        ChangeState(new SolitaireGameOverState(this));
        return;
    }

    if (completedCardsCount < totalCardsInCurrentGame && !CheckForPossibleMoves())
    {
        ChangeState(new SolitaireGameOverState(this));
    }
}

public bool CheckForPossibleMoves()
{
    // 1. Drawing from stock is always progress; recycling waste alone is not (can softlock forever)
    int stockCount = stock != null ? stock.Count : 0;
    if (stockCount > 0) return true;

    if (tableauPiles == null) return false;

    // 2. Waste top — only if it can land somewhere (empty stock + stuck waste should lose)
    CardDisplay wasteTop = GetTopCard(wastePile);
    if (wasteTop != null)
    {
        if (foundationPiles != null)
        {
            for (int f = 0; f < foundationPiles.Length; f++)
            {
                if (foundationPiles[f] == null || !foundationPiles[f].gameObject.activeSelf) continue;
                if (CanMoveToFoundation(wasteTop.cardData, f))
                    return true;
            }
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
        if (tableauPiles[i] == null) continue;
        CardDisplay top = GetTopCard(tableauPiles[i]);
        if (top == null) continue;
        if (foundationPiles == null) break;
        for (int f = 0; f < foundationPiles.Length; f++)
        {
            if (foundationPiles[f] == null || !foundationPiles[f].gameObject.activeSelf) continue;
            if (CanMoveToFoundation(top.cardData, f))
                return true;
        }
    }

    // 4. Tableau to Tableau (stack-aware capacity)
    for (int i = 0; i < tableauPiles.Length; i++)
    {
        if (tableauPiles[i] == null) continue;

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
                // Meaningful if it reveals a face-down card, consolidates, or uses an empty column
                // (empty-column relocates are legal in rules/UI — excluding them caused false Game Overs)
                int firstFaceUpIndex = bottomFaceUp.transform.GetSiblingIndex();
                if (firstFaceUpIndex > 0) return true;
                if (tableaus != null && k < tableaus.Length && tableaus[k] != null)
                {
                    if (tableaus[k].Count > 0) return true;
                    if (tableaus[k].Count == 0) return true;
                }
            }
        }
    }

    return false;
}

private IEnumerator PopVictoryCoin(Transform coin)
{
    if (coin == null) yield break;
    Vector3 baseScale = Vector3.one;
    coin.localScale = Vector3.zero;
    float elapsed = 0f;
    while (elapsed < 0.34f)
    {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / 0.34f);
        // Overshoot pop
        float s = t < 0.6f ? Mathf.Lerp(0f, 1.35f, t / 0.6f) : Mathf.Lerp(1.35f, 1f, (t - 0.6f) / 0.4f);
        coin.localScale = baseScale * s;
        yield return null;
    }
    coin.localScale = baseScale;
}

private IEnumerator FlashMoveCountRed()
{
    yield return FlashMoveCountColor(new Color(1f, 0.32f, 0.32f, 1f), 0.42f, 0.24f);
}

private IEnumerator FlashMoveCountAmber()
{
    yield return FlashMoveCountColor(new Color(1f, 0.8f, 0.32f, 1f), 0.36f, 0.18f);
}

private IEnumerator FlashMoveCountColor(Color flash, float duration, float scaleAmp)
{
    if (moveCountText == null) yield break;
    Color originalColor = moveCountText.color;
    moveCountText.color = flash;
    Vector3 originalScale = moveCountText.transform.localScale;
    float elapsed = 0f;
    while (elapsed < duration)
    {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.PingPong(elapsed * 6f, 1f);
        moveCountText.transform.localScale = originalScale * (1f + t * scaleAmp);
        yield return null;
    }
    moveCountText.color = originalColor;
    moveCountText.transform.localScale = originalScale;
}

public void Undo()
{
    if (!IsPlayInputAllowed || CardDraggable.IsAnyDragging) return;
    if (solitaireHistory == null || !solitaireHistory.CanUndo)
    {
        PlayFeedbackToast.Ensure()?.Show("Nothing to undo", 1.15f);
        return;
    }
    InvalidateVisualCleanups();
    solitaireHistory.Undo();
    // Soft settle so rewind reads as intentional, not a teleport
    RefreshAllPileLayouts();
    if (wastePile != null)
    {
        CardDisplay top = GetTopCard(wastePile);
        top?.GetComponent<CardMotion>()?.PopSnap(0.2f);
    }
    PlayFeedbackToast.Ensure()?.Show("Undone", 0.7f);
}

public CardDisplay FindCardDisplay(CardData data)
{
    if (data == null) return null;

    if (CardRegistry.Instance != null)
    {
        foreach (var display in CardRegistry.Instance.GetAllCards())
        {
            if (display != null && display.cardData == data) return display;
        }
    }

    // Cleanup/win SetActive(false) unregisters; Undo still needs inactive visuals
    foreach (CardDisplay display in UnityEngine.Object.FindObjectsByType<CardDisplay>(FindObjectsInactive.Include))
    {
        if (display != null && display.cardData == data) return display;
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
        case PileType.Foundation:
            if (foundations == null || index < 0 || index >= foundations.Length) return null;
            return foundations[index];
        case PileType.Tableau:
            if (tableaus == null || index < 0 || index >= tableaus.Length) return null;
            return tableaus[index];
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
        floor = Mathf.Max(floor, 44f);
    // Short stacks: don't crush the only cards you can see
    if (cardCount <= 3)
        floor = Mathf.Max(floor, baseCardSpacing * 0.6f);
    else if (cardCount <= 5)
        floor = Mathf.Max(floor, baseCardSpacing * 0.45f);
    else if (cardCount <= 7)
        floor = Mathf.Max(floor, baseCardSpacing * 0.36f);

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

        float containerHeight = tableausContainer != null ? tableausContainer.rect.height : 800f;
        float tableauSpacing = (type == PileType.Tableau) ? GetVerticalSpacing(totalCards, containerHeight) : 0;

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
                // Lift the top waste card a hair so the playable tip reads in the fan
                bool topOfFan = cardIndex == totalCards - 1;
                Vector3 fanPos = new Vector3(fanRelativeIndex * GetWasteFanSpacing(), topOfFan ? 94f : 0f, 0);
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

    int stockCount = stock != null ? stock.Count : 0;
    int wasteCount = waste != null ? waste.Count : 0;
    int tableauCount = 0;
    if (tableaus != null)
    {
        foreach (var t in tableaus)
            if (t != null) tableauCount += t.Count;
    }
    int foundationCount = 0;
    if (foundations != null)
    {
        foreach (var f in foundations)
            if (f != null) foundationCount += f.Count;
    }
    int completed = completedCardsCount;

    int totalFound = stockCount + wasteCount + tableauCount + foundationCount + completed;

    if (totalFound != totalCardsInCurrentGame)
    {
        ShipLog.Error($"[Card Audit] MISMATCH! Expected {totalCardsInCurrentGame}, Found {totalFound}. " +
                      $"S:{stockCount}, W:{wasteCount}, T:{tableauCount}, F:{foundationCount}, C:{completed}");

        Dictionary<CardCategory, List<int>> ranksFound = new Dictionary<CardCategory, List<int>>();
        void AddToFound(List<CardData> list)
        {
            if (list == null) return;
            foreach (var c in list)
            {
                if (c == null) continue;
                if (!ranksFound.ContainsKey(c.category)) ranksFound[c.category] = new List<int>();
                ranksFound[c.category].Add(c.rank);
            }
        }

        AddToFound(stock); AddToFound(waste);
        if (tableaus != null) foreach (var t in tableaus) AddToFound(t);
        if (foundations != null) foreach (var f in foundations) AddToFound(f);

        if (activeCategorySizes != null)
        {
            foreach (var kvp in activeCategorySizes)
            {
                List<int> foundRanks = ranksFound.ContainsKey(kvp.Key) ? ranksFound[kvp.Key] : new List<int>();
                foundRanks.Sort();

                ShipLog.Info($"[Card Audit] Category {kvp.Key}: {foundRanks.Count} cards in play. Target: {kvp.Value}.");
                ShipLog.Info($"[Card Audit]   Ranks in play: {string.Join(", ", foundRanks)}");

                // If completedCardsCount > 0 we don't know which ranks completed — only log when suspicious
                for (int r = 1; r <= kvp.Value; r++)
                {
                    if (!foundRanks.Contains(r) && completedCardsCount == 0)
                        ShipLog.Error($"[Card Audit] MISSING: {kvp.Key} Rank {r} is completely missing from all piles!");
                }
            }
        }
    }

    // Check for stuck piles
    if (foundations == null || foundationCategories == null || activeCategorySizes == null) return;
    for (int i = 0; i < foundations.Length; i++)
    {
        if (i >= foundationCategories.Length || foundations[i] == null) continue;
        CardCategory? cat = foundationCategories[i];
        if (!cat.HasValue) continue;
        if (activeCategorySizes.TryGetValue(cat.Value, out int required) && foundations[i].Count == required)
        {
            ShipLog.Warn($"[Card Audit] Foundation {i} ({cat.Value}) is FULL ({required}/{required}) but not completed. Forcing completion check.");
            InternalCheckCategoryCompletion(i);
        }
    }
}
}
