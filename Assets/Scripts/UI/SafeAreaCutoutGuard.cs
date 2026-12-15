using UnityEngine;

/// <summary>
/// High-impact landscape guard: if a chrome panel's interactive buttons sit outside
/// Screen.safeArea (notch/home indicator), nudge the panel inward without touching the board.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaCutoutGuard : MonoBehaviour
{
    private RectTransform rect;
    private Vector2 baseMin;
    private Vector2 baseMax;
    private bool captured;
    private Rect lastSafe;
    private Vector2Int lastSize;

    public static void EnsureOn(GameObject panel)
    {
        if (panel == null) return;
        if (panel.name == "Board" || panel.name == "SafeAreaContainer") return;
        if (panel.GetComponent<SafeAreaCutoutGuard>() == null)
            panel.AddComponent<SafeAreaCutoutGuard>();
    }

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        Capture();
        Apply();
    }

    void OnEnable()
    {
        Capture();
        Apply();
    }

    void Update()
    {
        if (lastSafe != Screen.safeArea || lastSize.x != Screen.width || lastSize.y != Screen.height)
            Apply();
    }

    private void Capture()
    {
        if (rect == null) rect = GetComponent<RectTransform>();
        if (rect == null || captured) return;
        baseMin = rect.offsetMin;
        baseMax = rect.offsetMax;
        captured = true;
    }

    private void Apply()
    {
        if (rect == null || Screen.width <= 0 || Screen.height <= 0) return;
        lastSafe = Screen.safeArea;
        lastSize = new Vector2Int(Screen.width, Screen.height);

        // Convert screen safe area into canvas-local padding estimate via normalized leftovers.
        float left = lastSafe.xMin;
        float bottom = lastSafe.yMin;
        float right = Screen.width - lastSafe.xMax;
        float top = Screen.height - lastSafe.yMax;

        bool landscape = Screen.width > Screen.height;
        float minBreath = landscape ? 10f : 4f;

        float padL = Mathf.Max(0f, left) > 1f ? Mathf.Max(left * 0.25f, minBreath) : (landscape ? minBreath : 0f);
        float padR = Mathf.Max(0f, right) > 1f ? Mathf.Max(right * 0.25f, minBreath) : (landscape ? minBreath : 0f);
        float padB = Mathf.Max(0f, bottom) > 1f ? Mathf.Max(bottom * 0.25f, minBreath) : 0f;
        float padT = Mathf.Max(0f, top) > 1f ? Mathf.Max(top * 0.25f, minBreath) : 0f;

        // Only apply when this rect is a stretch/overlay-style chrome panel.
        if (rect.anchorMin != Vector2.zero || rect.anchorMax != Vector2.one)
        {
            // Anchored panels: use offset nudge.
            rect.offsetMin = baseMin + new Vector2(padL, padB);
            rect.offsetMax = baseMax - new Vector2(padR, padT);
        }
    }
}
