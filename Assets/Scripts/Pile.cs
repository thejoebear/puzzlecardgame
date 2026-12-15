using UnityEngine;
using UnityEngine.UI;

public enum PileType
{
    Stock,
    Waste,
    Foundation,
    Tableau
}

public class Pile : MonoBehaviour
{
    public PileType type;
    public int index; // For foundation or tableau index
    public Image highlightImage;
    public Image silhouetteImage;
    public TMPro.TextMeshProUGUI countText;

    [Header("Refinement")]
    public float pulseSpeed = 2.4f;
    public float minHighlightAlpha = 0.52f;
    public float maxHighlightAlpha = 1f;
    public float silhouetteAlpha = 0.32f;
    public GameObject deckThicknessVisual; // New: Container for "fake" card layers to show depth
    public Sprite recycleSprite; // New: Icon for when stock is empty

    [Header("Foundation Milestones")]
    public Image auraImage;
    public float maxAuraScale = 1.48f;
    public float auraPulseSpeed = 0.42f;

    public bool isLocked = false;
    private GameObject lockOverlay;
    private GameObject emptyCue;
    private Sprite originalSilhouette;
    private SolitaireManager cachedManager;
    private bool lastEmptyCueVisible;

    private void Start()
    {
        if (silhouetteImage != null)
        {
            originalSilhouette = silhouetteImage.sprite;
            ApplySilhouetteAlpha();
        }
        if (auraImage != null) auraImage.gameObject.SetActive(false);
        cachedManager = FindAnyObjectByType<SolitaireManager>();
    }

    private void ApplySilhouetteAlpha()
    {
        if (silhouetteImage == null) return;
        Color c = silhouetteImage.color;
        // Foundations need a stronger empty-slot cue in landscape; stock recycle uses its own tint
        float a = silhouetteAlpha;
        if (type == PileType.Foundation)
            a = Screen.width > Screen.height ? 0.72f : 0.52f;
        else if (type == PileType.Tableau)
            a = Screen.width > Screen.height ? 0.48f : 0.40f;
        c.a = a;
        silhouetteImage.color = c;
    }

    private float baseAuraScale = 1.0f;
    private bool nearCompleteAura;
    private Color auraBaseColor = Color.white;
    private int lastScreenW = -1;

    private void Update()
    {
        if (lastScreenW != Screen.width)
        {
            lastScreenW = Screen.width;
            ApplySilhouetteAlpha();
        }

        // ... (existing highlight logic)
        if (highlightImage != null && highlightImage.gameObject.activeSelf)
        {
            float pulse = Mathf.PingPong(Time.time * pulseSpeed, 1f);
            float alpha = Mathf.Lerp(minHighlightAlpha, maxHighlightAlpha, pulse);
            Color c = highlightImage.color;
            c.a = alpha;
            highlightImage.color = c;
        }

        // Aura pulse — amp when one card from clear so the finish reads
        if (auraImage != null && auraImage.gameObject.activeSelf)
        {
            float speed = nearCompleteAura ? auraPulseSpeed * 7.0f : auraPulseSpeed;
            float amp = nearCompleteAura ? 0.42f : 0.16f;
            float pulse = Mathf.PingPong(Time.time * speed, amp);
            auraImage.transform.localScale = Vector3.one * (baseAuraScale + pulse);

            if (nearCompleteAura)
            {
                Color c = auraBaseColor;
                c.a = Mathf.Lerp(0.36f, 0.66f, Mathf.PingPong(Time.time * 3.2f, 1f));
                auraImage.color = c;
            }
        }

        UpdateStockVisuals();
        UpdateWasteVisuals();
        UpdateEmptyColumnCue();
    }

    public void UpdateFoundationAura(int currentCount, int targetCount, Color color)
    {
        if (auraImage == null) return;
        
        if (currentCount == 0 || targetCount <= 0)
        {
            auraImage.gameObject.SetActive(false);
            nearCompleteAura = false;
            return;
        }

        auraImage.gameObject.SetActive(true);
        nearCompleteAura = currentCount >= targetCount - 1 && currentCount < targetCount;
        auraBaseColor = color;
        Color auraColor = color;
        auraColor.a = nearCompleteAura ? 0.88f : 0.48f;
        auraImage.color = auraColor;
        
        float progress = (float)currentCount / targetCount;
        baseAuraScale = 1.0f + (progress * (nearCompleteAura ? 0.3f : 0.15f));
        auraImage.transform.localScale = Vector3.one * baseAuraScale;
    }

    public void UpdateStockVisuals()
    {
        if (type != PileType.Stock) return;

        if (cachedManager == null) cachedManager = FindAnyObjectByType<SolitaireManager>();
        var manager = cachedManager;
        int cardCount = 0;
        if (manager != null && manager.stock != null)
        {
            cardCount = manager.stock.Count;
        }
        else
        {
            foreach (Transform t in transform)
            {
                if (t.name != "Highlight" && t.name != "LockOverlay" && t.name != "Silhouette" && t.gameObject.activeSelf)
                    cardCount++;
            }
        }

        // 1. Deck Thickness
        if (deckThicknessVisual != null)
        {
            deckThicknessVisual.SetActive(cardCount > 1);
            float thicknessScale = Mathf.Min(2.2f, 1f + (cardCount * 0.03f));
            deckThicknessVisual.transform.localScale = new Vector3(1, thicknessScale, 1);
        }

        bool hasCards = cardCount > 0;
        bool canReshuffle = manager != null && manager.waste != null && manager.waste.Count > 0;

        // Stock Pile button/image visibility
        var stockImage = GetComponent<UnityEngine.UI.Image>();
        if (stockImage != null)
        {
            stockImage.enabled = hasCards || canReshuffle;
        }

        var stockButton = GetComponent<UnityEngine.UI.Button>();
        if (stockButton != null)
        {
            stockButton.interactable = hasCards || canReshuffle;
        }

        // 2. Silhouette/Recycle Logic
        if (silhouetteImage != null)
        {
            bool showSilhouette = !hasCards && canReshuffle;
            silhouetteImage.gameObject.SetActive(showSilhouette);
            
            if (showSilhouette)
            {
                if (silhouetteImage.sprite != recycleSprite)
                {
                    silhouetteImage.sprite = recycleSprite;
                }
                
                // Add a subtle rotation to the recycle icon
                silhouetteImage.transform.localRotation = Quaternion.Euler(0, 0, Time.time * 110f);
            }
            else
            {
                silhouetteImage.transform.localRotation = Quaternion.identity;
            }
        }

        // 3. Count Text Overlay
        if (countText == null)
        {
            Transform existingText = transform.Find("CountText");
            if (existingText != null)
            {
                countText = existingText.GetComponent<TMPro.TextMeshProUGUI>();
            }
            else
            {
                GameObject txtGo = new GameObject("CountText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
                txtGo.transform.SetParent(transform, false);
                txtGo.transform.SetAsLastSibling();
                
                RectTransform rt = txtGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                rt.anchoredPosition = Vector2.zero;
                
                countText = txtGo.GetComponent<TMPro.TextMeshProUGUI>();
                countText.alignment = TMPro.TextAlignmentOptions.Center;
                countText.fontSize = 32f;
                countText.fontStyle = TMPro.FontStyles.Bold;
                countText.raycastTarget = false;
            }
        }

        // Clean up any duplicate CountTexts if they exist
        foreach (Transform child in transform)
        {
            if (child.name == "CountText" && (countText == null || child.gameObject != countText.gameObject))
            {
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }

        countText.gameObject.SetActive(hasCards || canReshuffle);
        if (hasCards || canReshuffle)
        {
            // Landscape: slightly smaller so the stock badge doesn't dominate the top band
            bool landscape = Screen.width > Screen.height;
            countText.fontSize = landscape ? 28f : 34f;
            countText.text = hasCards ? cardCount.ToString() : "↻";
            if (!hasCards && canReshuffle)
            {
                float pulse = 1f + Mathf.PingPong(Time.time * 3.0f, 0.3f);
                countText.transform.localScale = Vector3.one * pulse;
                countText.color = new Color(0.8f, 1f, 0.92f, 1f);
            }
            else
            {
                countText.transform.localScale = Vector3.one;
                countText.color = Color.white;
            }
        }
    }

    public void UpdateWasteVisuals()
    {
        if (type != PileType.Waste) return;

        int cardCount = 0;
        foreach (Transform t in transform)
        {
            if (t.name != "Highlight" && t.name != "LockOverlay" && t.name != "Silhouette" && t.gameObject.activeSelf)
                cardCount++;
        }

        bool hasCards = cardCount > 0;

        var wasteImage = GetComponent<UnityEngine.UI.Image>();
        if (wasteImage != null)
        {
            wasteImage.enabled = hasCards;
        }

        if (silhouetteImage != null)
        {
            silhouetteImage.gameObject.SetActive(hasCards);
        }
    }

    public void SetAsRecycle(bool isRecycle)
    {
        if (silhouetteImage == null) return;
        silhouetteImage.sprite = isRecycle ? recycleSprite : originalSilhouette;
        silhouetteImage.gameObject.SetActive(true);
    }

    public void SetLocked(bool locked)
    {
        isLocked = locked;
        if (isLocked)
        {
            if (lockOverlay == null)
            {
                lockOverlay = new GameObject("LockOverlay", typeof(RectTransform), typeof(Image));
                lockOverlay.transform.SetParent(transform, false);
                lockOverlay.transform.SetAsLastSibling();
                RectTransform rt = lockOverlay.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                Image img = lockOverlay.GetComponent<Image>();
                img.color = new Color(0.04f, 0.04f, 0.14f, 0.88f);
                img.raycastTarget = true;

                // One centered label — avoid a second floating "LOCKED" fighting the playfield.
                GameObject lockIcon = new GameObject("Icon", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
                lockIcon.transform.SetParent(lockOverlay.transform, false);
                RectTransform iconRt = lockIcon.GetComponent<RectTransform>();
                iconRt.anchorMin = Vector2.zero;
                iconRt.anchorMax = Vector2.one;
                iconRt.offsetMin = Vector2.zero;
                iconRt.offsetMax = Vector2.zero;
                TMPro.TextMeshProUGUI tmp = lockIcon.GetComponent<TMPro.TextMeshProUGUI>();
                tmp.text = "LOCKED";
                tmp.fontSize = Screen.width > Screen.height ? 18f : 22f;
                tmp.fontStyle = TMPro.FontStyles.Bold;
                tmp.alignment = TMPro.TextAlignmentOptions.Center;
                tmp.color = new Color(1f, 0.84f, 0.28f, 1f);
                tmp.raycastTarget = false;
            }
            else
            {
                var tmp = lockOverlay.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (tmp != null)
                {
                    tmp.text = "LOCKED";
                    tmp.fontSize = Screen.width > Screen.height ? 18f : 22f;
                }
            }
            lockOverlay.SetActive(true);
            // Silhouette under the overlay reads as a second badge — hide while locked.
            if (silhouetteImage != null) silhouetteImage.gameObject.SetActive(false);
        }
        else if (lockOverlay != null)
        {
            lockOverlay.SetActive(false);
            if (silhouetteImage != null && type == PileType.Foundation)
                silhouetteImage.gameObject.SetActive(true);
        }
    }

    private void UpdateEmptyColumnCue()
    {
        if (type != PileType.Tableau) return;

        int cardCount = 0;
        foreach (Transform t in transform)
        {
            if (t.name == "Highlight" || t.name == "LockOverlay" || t.name == "Silhouette"
                || t.name == "EmptyCue" || t.name == "Aura" || t.name == "CountText")
                continue;
            if (t.GetComponent<CardDisplay>() != null && t.gameObject.activeSelf)
                cardCount++;
        }

        bool show = cardCount == 0 && !isLocked;
        if (!show)
        {
            if (emptyCue != null && emptyCue.activeSelf) emptyCue.SetActive(false);
            lastEmptyCueVisible = false;
            return;
        }

        EnsureEmptyCue();
        if (emptyCue == null) return;

        bool landscape = Screen.width > Screen.height;
        emptyCue.SetActive(true);
        if (!lastEmptyCueVisible)
        {
            // Soft pop when a column first empties mid-hand.
            emptyCue.transform.localScale = Vector3.one * 0.92f;
            lastEmptyCueVisible = true;
        }
        else
        {
            emptyCue.transform.localScale = Vector3.Lerp(
                emptyCue.transform.localScale, Vector3.one, Time.unscaledDeltaTime * 8f);
        }

        var tmp = emptyCue.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        if (tmp != null)
        {
            tmp.text = "Empty · any card";
            tmp.fontSize = landscape ? 15f : 17f;
            tmp.color = new Color(1f, 0.92f, 0.55f, 0.96f);
        }
    }

    private void EnsureEmptyCue()
    {
        if (emptyCue != null) return;

        Transform existing = transform.Find("EmptyCue");
        if (existing != null)
        {
            emptyCue = existing.gameObject;
            return;
        }

        float cardWidth = 150f;
        float cardHeight = 210f;
        // Match silhouette card footprint when possible.
        if (silhouetteImage != null)
        {
            RectTransform silRt = silhouetteImage.rectTransform;
            if (silRt != null && silRt.sizeDelta.x > 1f)
            {
                cardWidth = silRt.sizeDelta.x;
                cardHeight = silRt.sizeDelta.y;
            }
        }

        emptyCue = new GameObject("EmptyCue", typeof(RectTransform), typeof(Image));
        emptyCue.transform.SetParent(transform, false);
        emptyCue.transform.SetAsLastSibling();
        RectTransform rt = emptyCue.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(cardWidth, cardHeight);

        Image plate = emptyCue.GetComponent<Image>();
        plate.color = new Color(0.05f, 0.06f, 0.14f, 0.55f);
        plate.raycastTarget = false;

        GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        labelGo.transform.SetParent(emptyCue.transform, false);
        RectTransform labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = new Vector2(0.06f, 0.38f);
        labelRt.anchorMax = new Vector2(0.94f, 0.62f);
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;

        TMPro.TextMeshProUGUI tmp = labelGo.GetComponent<TMPro.TextMeshProUGUI>();
        tmp.text = "Empty · any card";
        tmp.fontSize = 15f;
        tmp.fontStyle = TMPro.FontStyles.Bold;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.enableWordWrapping = true;
        tmp.color = new Color(1f, 0.92f, 0.55f, 0.96f);
        tmp.raycastTarget = false;
    }

    public void SetHighlight(bool active, Color? color = null)
{
        if (highlightImage != null)
        {
            highlightImage.gameObject.SetActive(active);
            if (active && color.HasValue) highlightImage.color = color.Value;
        }
    }
}
