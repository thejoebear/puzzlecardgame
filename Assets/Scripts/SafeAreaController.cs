using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class SafeAreaController : MonoBehaviour
{
    [Tooltip("Extra normalized inset on top of Screen.safeArea (landscape notches / home indicators).")]
    public Vector2 extraNormalizedPadding = new Vector2(0.01f, 0.008f);

    [Tooltip("When true, only pad chrome UI; skip aggressive board-style collapse guards.")]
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

        Vector2 anchorMin = safeArea.position;
        Vector2 anchorMax = safeArea.position + safeArea.size;

        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        bool landscape = Screen.width > Screen.height;
        bool hasNotchLikeInsets = safeArea.xMin > 1f || safeArea.yMin > 1f
            || (Screen.width - safeArea.xMax) > 1f || (Screen.height - safeArea.yMax) > 1f;

        float padX;
        float padY;
        float bottomExtra = 0f;
        if (chromeOnlyPadding)
        {
            // Chrome menus/HUD: always keep a little landscape breathing room for bezels.
            padX = landscape ? Mathf.Max(extraNormalizedPadding.x, 0.016f) : extraNormalizedPadding.x;
            padY = landscape ? Mathf.Max(extraNormalizedPadding.y, 0.012f) : extraNormalizedPadding.y;
            if (!hasNotchLikeInsets && !landscape)
            {
                padX = 0f;
                padY = 0f;
            }
        }
        else
        {
            // Board/shared root: short-landscape reclaim from playability (#3).
            bool shortLandscape = landscape && Screen.height < Screen.width * 0.52f;
            float landPadX = shortLandscape ? 0.012f : 0.019f;
            float landPadY = shortLandscape ? 0.012f : 0.016f;
            padX = (landscape && hasNotchLikeInsets) ? Mathf.Max(extraNormalizedPadding.x, landPadX)
                : (hasNotchLikeInsets ? extraNormalizedPadding.x : 0f);
            padY = (landscape && hasNotchLikeInsets) ? Mathf.Max(extraNormalizedPadding.y, landPadY)
                : (hasNotchLikeInsets ? extraNormalizedPadding.y : 0f);
            bottomExtra = (landscape && hasNotchLikeInsets) ? 0.01f : 0f;
        }

        anchorMin.x = Mathf.Clamp01(anchorMin.x + padX);
        anchorMin.y = Mathf.Clamp01(anchorMin.y + padY + bottomExtra);
        anchorMax.x = Mathf.Clamp01(anchorMax.x - padX);
        anchorMax.y = Mathf.Clamp01(anchorMax.y - padY);

        // Keep a usable playfield if pads would collapse the rect
        if (anchorMax.x - anchorMin.x < 0.55f || anchorMax.y - anchorMin.y < 0.55f)
        {
            anchorMin.x = Mathf.Clamp01(safeArea.xMin / Screen.width);
            anchorMin.y = Mathf.Clamp01(safeArea.yMin / Screen.height);
            anchorMax.x = Mathf.Clamp01(safeArea.xMax / Screen.width);
            anchorMax.y = Mathf.Clamp01(safeArea.yMax / Screen.height);
        }

        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
    }
}
