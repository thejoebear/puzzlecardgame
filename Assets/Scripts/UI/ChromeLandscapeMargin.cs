using UnityEngine;

/// <summary>
/// Extra landscape padding for chrome UI that already sits inside SafeAreaContainer.
/// Uses asymmetric cutout leftovers so notch-side chrome clears the bezel.
/// Leaves board/tableau layout alone — only nudges this panel's rect offsets.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class ChromeLandscapeMargin : MonoBehaviour
{
    public float landscapePadPx = 12f;
    public float portraitPadPx = 4f;
    public float notchBiasPx = 8f;

    private RectTransform rect;
    private Vector2 baseMin;
    private Vector2 baseMax;
    private bool captured;
    private bool lastLandscape;
    private Vector2Int lastSize;
    private Rect lastSafeArea;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        CaptureBase();
        Apply();
    }

    void OnEnable()
    {
        CaptureBase();
        Apply();
    }

    void Update()
    {
        bool landscape = Screen.width > Screen.height;
        if (landscape != lastLandscape
            || lastSize.x != Screen.width
            || lastSize.y != Screen.height
            || lastSafeArea != Screen.safeArea)
            Apply();
    }

    private void CaptureBase()
    {
        if (rect == null) rect = GetComponent<RectTransform>();
        if (rect == null) return;
        if (!captured)
        {
            baseMin = rect.offsetMin;
            baseMax = rect.offsetMax;
            captured = true;
        }
    }

    private void Apply()
    {
        if (rect == null) return;
        lastLandscape = Screen.width > Screen.height;
        lastSize = new Vector2Int(Screen.width, Screen.height);
        lastSafeArea = Screen.safeArea;

        float basePad = lastLandscape ? landscapePadPx : portraitPadPx;
        float left = basePad;
        float right = basePad;
        float bottom = basePad;
        float top = basePad;

        if (Screen.width > 0 && Screen.height > 0)
        {
            Rect sa = Screen.safeArea;
            float leftInset = sa.xMin;
            float rightInset = Screen.width - sa.xMax;
            float bottomInset = sa.yMin;
            float topInset = Screen.height - sa.yMax;

            // Bias toward the heavier cutout so nested chrome clears the notch.
            if (leftInset >= rightInset) left += notchBiasPx;
            else right += notchBiasPx;
            if (topInset >= bottomInset) top += notchBiasPx * 0.5f;
            else bottom += notchBiasPx * 0.5f;

            // If the parent SafeArea already ate most of the inset, keep a minimum bezel breath.
            if (lastLandscape)
            {
                left = Mathf.Max(left, 10f);
                right = Mathf.Max(right, 10f);
            }
        }

        rect.offsetMin = baseMin + new Vector2(left, bottom);
        rect.offsetMax = baseMax - new Vector2(right, top);
    }
}
