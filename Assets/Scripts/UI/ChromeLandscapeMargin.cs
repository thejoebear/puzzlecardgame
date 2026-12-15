using UnityEngine;

/// <summary>
/// Extra landscape padding for chrome UI that already sits inside SafeAreaContainer.
/// Leaves board/tableau layout alone — only nudges this panel's rect offsets.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class ChromeLandscapeMargin : MonoBehaviour
{
    public float landscapePadPx = 12f;
    public float portraitPadPx = 4f;

    private RectTransform rect;
    private Vector2 baseMin;
    private Vector2 baseMax;
    private bool captured;
    private bool lastLandscape;
    private Vector2Int lastSize;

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
        if (landscape != lastLandscape || lastSize.x != Screen.width || lastSize.y != Screen.height)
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
        float pad = lastLandscape ? landscapePadPx : portraitPadPx;
        rect.offsetMin = baseMin + new Vector2(pad, pad);
        rect.offsetMax = baseMax - new Vector2(pad, pad);
    }
}
