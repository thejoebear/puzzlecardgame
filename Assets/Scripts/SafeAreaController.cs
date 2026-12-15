using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class SafeAreaController : MonoBehaviour
{
    [Tooltip("Extra normalized inset on top of Screen.safeArea (landscape notches / home indicators).")]
    public Vector2 extraNormalizedPadding = new Vector2(0.01f, 0.008f);

    [Tooltip("When true, only pad chrome UI; use asymmetric notch insets.")]
    public bool chromeOnlyPadding = false;

    private RectTransform rectTransform;
    private Rect lastSafeArea = new Rect(0, 0, 0, 0);
    private Vector2Int lastScreenSize;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        ApplySafeArea(force: true);
    }

    void OnEnable()
    {
        ApplySafeArea(force: true);
    }

    void Update()
    {
        // Cheap: only re-apply when safe area or resolution changes (rotation / multitasking).
        if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
            ApplySafeArea(force: false);
    }

    private void ApplySafeArea(bool force)
    {
        if (rectTransform == null) return;
        if (Screen.width <= 0 || Screen.height <= 0) return;

        Rect safeArea = Screen.safeArea;
        if (!force && lastSafeArea == safeArea && lastScreenSize.x == Screen.width && lastScreenSize.y == Screen.height)
            return;

        lastSafeArea = safeArea;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);

        if (Screen.width <= 0 || Screen.height <= 0) return;

        // Asymmetric: honor the real left/right/top/bottom cutouts (notch often one side in landscape).
        float minX = safeArea.xMin / Screen.width;
        float minY = safeArea.yMin / Screen.height;
        float maxX = safeArea.xMax / Screen.width;
        float maxY = safeArea.yMax / Screen.height;

        bool landscape = Screen.width > Screen.height;
        bool hasNotchLikeInsets = safeArea.xMin > 1f || safeArea.yMin > 1f
            || (Screen.width - safeArea.xMax) > 1f || (Screen.height - safeArea.yMax) > 1f;

        float extraLeft;
        float extraRight;
        float extraBottom;
        float extraTop;

        if (chromeOnlyPadding)
        {
            float baseX = Mathf.Max(extraNormalizedPadding.x, landscape ? 0.016f : 0.01f);
            float baseY = Mathf.Max(extraNormalizedPadding.y, landscape ? 0.012f : 0.008f);
            if (!hasNotchLikeInsets && !landscape)
            {
                baseX = 0f;
                baseY = 0f;
            }

            // Add more pad on the side that already has the larger inset (notch / Dynamic Island).
            float leftInset = minX;
            float rightInset = 1f - maxX;
            extraLeft = baseX + (leftInset >= rightInset ? 0.004f : 0f);
            extraRight = baseX + (rightInset > leftInset ? 0.004f : 0f);
            extraBottom = baseY;
            extraTop = baseY;
        }
        else
        {
            // Board/shared root: short-landscape reclaim from playability (#3).
            bool shortLandscape = landscape && Screen.height < Screen.width * 0.52f;
            float landPadX = shortLandscape ? 0.012f : 0.019f;
            float landPadY = shortLandscape ? 0.012f : 0.016f;
            float padX = (landscape && hasNotchLikeInsets) ? Mathf.Max(extraNormalizedPadding.x, landPadX)
                : (hasNotchLikeInsets ? extraNormalizedPadding.x : 0f);
            float padY = (landscape && hasNotchLikeInsets) ? Mathf.Max(extraNormalizedPadding.y, landPadY)
                : (hasNotchLikeInsets ? extraNormalizedPadding.y : 0f);
            extraLeft = extraRight = padX;
            extraBottom = padY + ((landscape && hasNotchLikeInsets) ? 0.01f : 0f);
            extraTop = padY;
        }

        minX = Mathf.Clamp01(minX + extraLeft);
        minY = Mathf.Clamp01(minY + extraBottom);
        maxX = Mathf.Clamp01(maxX - extraRight);
        maxY = Mathf.Clamp01(maxY - extraTop);

        if (maxX - minX < 0.55f || maxY - minY < 0.55f)
        {
            minX = Mathf.Clamp01(safeArea.xMin / Screen.width);
            minY = Mathf.Clamp01(safeArea.yMin / Screen.height);
            maxX = Mathf.Clamp01(safeArea.xMax / Screen.width);
            maxY = Mathf.Clamp01(safeArea.yMax / Screen.height);
        }

        rectTransform.anchorMin = new Vector2(minX, minY);
        rectTransform.anchorMax = new Vector2(maxX, maxY);
    }
}
