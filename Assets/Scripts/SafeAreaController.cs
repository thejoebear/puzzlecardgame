using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class SafeAreaController : MonoBehaviour
{
    [Tooltip("Extra normalized inset applied on top of Screen.safeArea (helps landscape notches / home indicators).")]
    public Vector2 extraNormalizedPadding = new Vector2(0.01f, 0.008f);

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
        float padX = landscape ? Mathf.Max(extraNormalizedPadding.x, 0.012f) : extraNormalizedPadding.x;
        float padY = landscape ? Mathf.Max(extraNormalizedPadding.y, 0.01f) : extraNormalizedPadding.y;

        anchorMin.x = Mathf.Clamp01(anchorMin.x + padX);
        anchorMin.y = Mathf.Clamp01(anchorMin.y + padY);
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
