using UnityEngine;
using UnityEngine.UI;

[ExecuteInEditMode]
public class AdaptiveColumnScaler : MonoBehaviour
{
    [Header("References")]
    public RectTransform tableausContainer;

    [Header("Width Settings")]
    public float targetColumnWidth = 200f;
    public float minSpacing = 30f;
    public float maxSpacing = 100f;
    public float horizontalPadding = 120f;
    public bool useDynamicSpacing = true;
    public float maxScale = 1.0f;
    public float minScale = 0.4f;

    [Header("Height Settings")]
    [Tooltip("Card height at scale 1 used to budget tall tableau stacks on 4:3 iPads.")]
    public float targetCardHeight = 280f;
    [Tooltip("Assumed max face-up cards in a column for height fitting.")]
    public int estimatedMaxStackCards = 8;
    public float verticalCardOverlap = 0.28f;
    public float verticalPadding = 80f;

    [Header("Optional Alignment")]
    public RectTransform topPilesContainer;

    private RectTransform rectTransform;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    void LateUpdate()
    {
        if (tableausContainer == null || rectTransform == null) return;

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

        HorizontalLayoutGroup tableauHLG = tableausContainer.GetComponent<HorizontalLayoutGroup>();

        float baseNeededWidth = (columnCount * targetColumnWidth) + ((columnCount - 1) * minSpacing) + horizontalPadding;
        if (tableauHLG != null)
            baseNeededWidth += tableauHLG.padding.left + tableauHLG.padding.right;

        float availableWidth = rectTransform.rect.width;
        float availableHeight = rectTransform.rect.height;

        float widthScale = 1f;
        if (availableWidth > 0 && baseNeededWidth > availableWidth)
            widthScale = availableWidth / baseNeededWidth;

        // Height budget: tall deal stacks on ~4:3 iPad landscape.
        float stackSpan = targetCardHeight * (1f + (estimatedMaxStackCards - 1) * verticalCardOverlap);
        float baseNeededHeight = stackSpan + verticalPadding;
        float heightScale = 1f;
        if (availableHeight > 0 && baseNeededHeight > availableHeight)
            heightScale = availableHeight / baseNeededHeight;

        float scale = Mathf.Clamp(Mathf.Min(widthScale, heightScale), minScale, maxScale);
        transform.localScale = new Vector3(scale, scale, 1f);

        if (scale < 0.999f)
        {
            if (tableauHLG != null) tableauHLG.spacing = minSpacing;
        }
        else if (useDynamicSpacing && columnCount > 1 && tableauHLG != null && availableWidth > 0)
        {
            float extraWidth = availableWidth - baseNeededWidth;
            float extraSpacing = extraWidth / (columnCount - 1);
            tableauHLG.spacing = Mathf.Clamp(minSpacing + extraSpacing, minSpacing, maxSpacing);
        }
        else if (tableauHLG != null)
        {
            tableauHLG.spacing = minSpacing;
        }

        SyncTopPiles(tableauHLG, columnCount);
    }

    private void SyncTopPiles(HorizontalLayoutGroup tableauHLG, int columnCount)
    {
        if (topPilesContainer == null || tableauHLG == null || columnCount <= 1) return;

        HorizontalLayoutGroup topHLG = topPilesContainer.GetComponent<HorizontalLayoutGroup>();
        if (topHLG == null) return;

        float tableauTotalWidth = (columnCount * targetColumnWidth) + ((columnCount - 1) * tableauHLG.spacing);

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

        if (stockWidth <= 0) stockWidth = 320f;
        if (foundationWidth <= 0) foundationWidth = 660f;

        float neededSpacing = (tableauTotalWidth / 2f) - (foundationWidth / 2f) - stockWidth;
        topHLG.spacing = Mathf.Max(30f, neededSpacing);
        topHLG.padding.left = tableauHLG.padding.left;
        topHLG.padding.right = tableauHLG.padding.right;
    }
}
