using UnityEngine;
using UnityEngine.UI;

[ExecuteInEditMode]
public class AdaptiveColumnScaler : MonoBehaviour
{
    [Header("References")]
    public RectTransform tableausContainer;

    [Header("Settings")]
    public float targetColumnWidth = 200f;
    public float minSpacing = 16f;
    public float maxSpacing = 90f;
    public float horizontalPadding = 44f; // Total L+R padding beyond HLG padding
    public bool useDynamicSpacing = true;
    public float maxScale = 1.0f;
    public float minScale = 0.9f;

    [Header("Landscape / Height")]
    public float landscapeMinScale = 0.88f;
    public float landscapeMaxSpacing = 62f;
    public float portraitSidePadding = 36f;
    public float landscapeSidePadding = 6f;
    public float portraitVerticalPadding = 18f;
    public float landscapeVerticalPadding = 4f;
    public float stockWasteMinSpacing = 22f;
    public float stockWasteMaxSpacing = 74f;
    public float foundationMinSpacing = 38f;
    public float foundationMaxSpacing = 96f;

    [Header("Optional Alignment")]
    public RectTransform topPilesContainer;

    private RectTransform rectTransform;
    private VerticalLayoutGroup stackVlg;
    private Vector2 lastAppliedSize;
    private float lastAppliedScale = -1f;
    private SolitaireManager cachedSolitaire;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        stackVlg = GetComponent<VerticalLayoutGroup>();
    }

    void LateUpdate()
    {
        if (tableausContainer == null)
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            return;
        }
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (stackVlg == null) stackVlg = GetComponent<VerticalLayoutGroup>();

        int columnCount = 0;
        foreach (Transform child in tableausContainer)
        {
            if (child.gameObject.activeSelf && child.name != "Highlight")
                columnCount++;
        }

        if (columnCount == 0)
        {
            transform.localScale = Vector3.one;
            return;
        }

        float availableWidth = rectTransform.rect.width;
        float availableHeight = rectTransform.rect.height;
        if (availableWidth <= 1f || availableHeight <= 1f) return;

        bool landscape = availableWidth >= availableHeight * 1.05f;
        // Short landscape phones (≈16:9 and flatter): reclaim chrome so cards stay above the 0.88 floor longer
        bool shortLandscape = landscape && availableHeight < availableWidth * 0.52f;
        float sidePad = landscape ? landscapeSidePadding : portraitSidePadding;
        float vertPad = landscape ? landscapeVerticalPadding : portraitVerticalPadding;
        float spacingCap = landscape ? landscapeMaxSpacing : maxSpacing;
        float scaleFloor = landscape ? landscapeMinScale : minScale;
        if (shortLandscape)
        {
            sidePad = Mathf.Min(sidePad, 2f);
            vertPad = 0f;
        }

        ApplyStackPadding(sidePad, vertPad, landscape);
        CompressHeaderChrome(landscape);

        HorizontalLayoutGroup tableauHLG = tableausContainer.GetComponent<HorizontalLayoutGroup>();
        float hlgPad = 0f;
        if (tableauHLG != null)
        {
            // Keep HLG padding light; stack padding owns safe margins
            int edge = Mathf.RoundToInt(Mathf.Max(shortLandscape ? 4f : 8f, sidePad * 0.35f));
            tableauHLG.padding.left = edge;
            tableauHLG.padding.right = edge;
            hlgPad = tableauHLG.padding.left + tableauHLG.padding.right;
        }

        float colWidth = landscape ? Mathf.Min(targetColumnWidth, shortLandscape ? 160f : 168f) : targetColumnWidth;
        float hPad = shortLandscape ? Mathf.Min(horizontalPadding, 22f) : horizontalPadding;
        float baseNeededWidth = (columnCount * colWidth) + ((columnCount - 1) * minSpacing) + hPad + hlgPad;

        // Height budget: top piles + tableau flexible area. Prefer shrinking scale over crushing cards.
        float topHeight = EstimateTopPilesHeight();
        float heightBudget = Mathf.Max(180f, availableHeight - topHeight - vertPad * 2f - 10f);
        float heightDivisor = shortLandscape ? 330f : 350f;
        float heightScale = Mathf.Clamp(heightBudget / heightDivisor, scaleFloor, maxScale);

        float widthScale = 1f;
        if (baseNeededWidth > availableWidth)
            widthScale = Mathf.Clamp(availableWidth / baseNeededWidth, scaleFloor, maxScale);

        float scale = Mathf.Min(widthScale, heightScale);
        scale = Mathf.Clamp(scale, scaleFloor, maxScale);

        // Avoid thrashing from tiny rect changes
        Vector2 sizeKey = new Vector2(availableWidth, availableHeight);
        bool scaleChanged = lastAppliedScale < 0f || Mathf.Abs(scale - lastAppliedScale) > 0.02f;
        if (Vector2.Distance(sizeKey, lastAppliedSize) >= 1.5f || scaleChanged)
        {
            lastAppliedSize = sizeKey;
            lastAppliedScale = scale;
        }

        transform.localScale = new Vector3(scale, scale, 1f);

        if (tableauHLG != null)
        {
            if (useDynamicSpacing && columnCount > 1 && scale >= 0.96f)
            {
                float scaledNeed = (columnCount * colWidth) + ((columnCount - 1) * minSpacing) + horizontalPadding + hlgPad;
                float extraWidth = availableWidth - scaledNeed;
                float extraSpacing = extraWidth / (columnCount - 1);
                tableauHLG.spacing = Mathf.Clamp(minSpacing + extraSpacing, minSpacing, spacingCap);
            }
            else
            {
                tableauHLG.spacing = minSpacing;
            }
        }

        SyncTopPiles(columnCount, colWidth, tableauHLG, landscape);
        SyncStockWasteAndFoundations(landscape, scale);

        // When scale jumps (rotate / resize), reflow card staggers to match new column height
        if (Application.isPlaying && scaleChanged)
        {
            if (cachedSolitaire == null)
                cachedSolitaire = Object.FindAnyObjectByType<SolitaireManager>();
            cachedSolitaire?.RefreshAllPileLayouts();
        }
    }

    private void ApplyStackPadding(float sidePad, float vertPad, bool landscape)
    {
        if (stackVlg == null) return;
        int side = Mathf.RoundToInt(sidePad);
        int vert = Mathf.RoundToInt(vertPad);
        stackVlg.padding.left = side;
        stackVlg.padding.right = side;
        stackVlg.padding.top = vert;
        stackVlg.padding.bottom = Mathf.Max(vert, landscape ? 10 : 14);
        stackVlg.spacing = landscape ? 8f : 11f;
    }

    private void CompressHeaderChrome(bool landscape)
    {
        // First layout child is typically the in-board header (moves / stars).
        // Keep enough height for level / moves / Undo / Hint / MENU without overlap.
        if (rectTransform == null || rectTransform.childCount == 0) return;
        Transform header = rectTransform.GetChild(0);
        if (header == null || header == tableausContainer || header == topPilesContainer) return;

        LayoutElement le = header.GetComponent<LayoutElement>();
        if (le == null) return;

        if (le.preferredHeight > 0f)
            le.preferredHeight = landscape ? Mathf.Clamp(le.preferredHeight, 52f, 64f) : Mathf.Max(le.preferredHeight, 100f);
        else if (landscape)
            le.preferredHeight = 58f;
    }

    private float EstimateTopPilesHeight()
    {
        if (topPilesContainer == null) return 200f;
        LayoutElement le = topPilesContainer.GetComponent<LayoutElement>();
        if (le != null && le.preferredHeight > 0f) return le.preferredHeight;
        float h = topPilesContainer.rect.height;
        return h > 1f ? h : 200f;
    }

    private void SyncTopPiles(int columnCount, float colWidth, HorizontalLayoutGroup tableauHLG, bool landscape)
    {
        if (topPilesContainer == null || tableauHLG == null || columnCount <= 1) return;

        HorizontalLayoutGroup topHLG = topPilesContainer.GetComponent<HorizontalLayoutGroup>();
        if (topHLG == null) return;

        float tableauTotalWidth = (columnCount * colWidth) + ((columnCount - 1) * tableauHLG.spacing);

        float stockWidth = 0f;
        float foundationWidth = 0f;

        if (topPilesContainer.childCount >= 2)
        {
            RectTransform stockRT = topPilesContainer.GetChild(0) as RectTransform;
            RectTransform foundationRT = topPilesContainer.GetChild(1) as RectTransform;

            if (stockRT != null)
            {
                LayoutElement stockLE = stockRT.GetComponent<LayoutElement>();
                stockWidth = (stockLE != null && stockLE.preferredWidth > 0) ? stockLE.preferredWidth : stockRT.rect.width;
            }
            if (foundationRT != null)
            {
                LayoutElement foundationLE = foundationRT.GetComponent<LayoutElement>();
                foundationWidth = (foundationLE != null && foundationLE.preferredWidth > 0) ? foundationLE.preferredWidth : foundationRT.rect.width;
            }
        }

        if (stockWidth <= 0) stockWidth = landscape ? 288f : 328f;
        if (foundationWidth <= 0) foundationWidth = landscape ? 560f : 660f;

        float neededSpacing = (tableauTotalWidth * 0.5f) - (foundationWidth * 0.5f) - stockWidth;
        float minTop = landscape ? 24f : 30f;
        topHLG.spacing = Mathf.Max(minTop, neededSpacing);

        topHLG.padding.left = tableauHLG.padding.left;
        topHLG.padding.right = tableauHLG.padding.right;

        // Shorter top band in landscape to free tableau height
        LayoutElement topLe = topPilesContainer.GetComponent<LayoutElement>();
        if (topLe != null)
        {
            bool shortLandscape = landscape && Screen.height < Screen.width * 0.52f;
            // Give stock/waste + foundations room so waste doesn't look orphaned mid-board.
            topLe.preferredHeight = landscape ? (shortLandscape ? 56f : 68f) : 120f;
        }
    }

    private void SyncStockWasteAndFoundations(bool landscape, float scale)
    {
        if (topPilesContainer == null || topPilesContainer.childCount < 2) return;

        // StockWasteGroup
        Transform stockGroup = topPilesContainer.GetChild(0);
        if (stockGroup != null)
        {
            HorizontalLayoutGroup sw = stockGroup.GetComponent<HorizontalLayoutGroup>();
            if (sw != null)
            {
                float room = landscape ? stockWasteMaxSpacing : (stockWasteMinSpacing + 12f);
                sw.spacing = Mathf.Lerp(stockWasteMinSpacing, room, Mathf.Clamp01(scale));
            }

            LayoutElement swLe = stockGroup.GetComponent<LayoutElement>();
            if (swLe != null)
                swLe.preferredWidth = landscape ? 480f : 442f;

            // Give waste room for a 3-card fan without clipping into stock
            if (stockGroup.childCount >= 2)
            {
                LayoutElement wasteLe = stockGroup.GetChild(1).GetComponent<LayoutElement>();
                if (wasteLe != null)
                    wasteLe.preferredWidth = landscape ? 420f : 396f;
            }
        }

        // FoundationsGroup — shrink preferred width when fewer slots are active
        Transform foundations = topPilesContainer.GetChild(1);
        if (foundations != null)
        {
            int activeFoundations = 0;
            foreach (Transform child in foundations)
            {
                if (child.gameObject.activeSelf && child.name.StartsWith("Foundation"))
                    activeFoundations++;
            }
            if (activeFoundations <= 0) activeFoundations = foundations.childCount;

            HorizontalLayoutGroup fg = foundations.GetComponent<HorizontalLayoutGroup>();
            float spacing;
            if (fg != null)
            {
                float room = landscape ? foundationMaxSpacing : (foundationMinSpacing + 24f);
                spacing = Mathf.Lerp(foundationMinSpacing, room, Mathf.Clamp01(scale));
                // Fewer slots → open the gaps so two foundations don't look stranded left
                if (activeFoundations <= 2) spacing = Mathf.Max(spacing, landscape ? 76f : 84f);
                else if (activeFoundations == 3) spacing = Mathf.Max(spacing, landscape ? 50f : 58f);
                fg.spacing = spacing;
            }
            else spacing = foundationMinSpacing;

            LayoutElement fLe = foundations.GetComponent<LayoutElement>();
            if (fLe != null)
            {
                float slotW = 150f;
                float width = activeFoundations * slotW + Mathf.Max(0, activeFoundations - 1) * spacing;
                float cap = landscape ? 600f : 680f;
                fLe.preferredWidth = Mathf.Clamp(width + 24f, 280f, cap);
            }
        }
    }
}
