using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Scales HUD chrome (AbilityBar / coin displays) with text-scale preference
/// without touching tableau card layout.
/// </summary>
public class AccessibilityHudScaler : MonoBehaviour
{
    private static readonly string[] HudRoots =
    {
        "AbilityBar",
        "HUDCoinDisplay",
        "MenuCoinDisplay",
        "LevelSelectCoinDisplay"
    };

    private Vector3 _baseScale = Vector3.one;
    private bool _captured;
    private float _lastScale = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        foreach (string name in HudRoots)
        {
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas == null) continue;
                foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name == name && t.GetComponent<AccessibilityHudScaler>() == null)
                        t.gameObject.AddComponent<AccessibilityHudScaler>();
                }
            }
        }
    }

    void OnEnable()
    {
        Capture();
        Apply();
        AccessibilitySettings.Changed -= Apply;
        AccessibilitySettings.Changed += Apply;
    }

    void OnDisable()
    {
        AccessibilitySettings.Changed -= Apply;
    }

    void LateUpdate()
    {
        float s = AccessibilitySettings.TextScale;
        if (Mathf.Abs(s - _lastScale) > 0.001f) Apply();
    }

    private void Capture()
    {
        if (_captured) return;
        _baseScale = transform.localScale;
        if (_baseScale == Vector3.zero) _baseScale = Vector3.one;
        _captured = true;
    }

    private void Apply()
    {
        Capture();
        float s = Mathf.Lerp(1f, AccessibilitySettings.TextScale, 0.65f);
        // Keep HUD readable without swallowing the board.
        s = Mathf.Clamp(s, 1f, 1.2f);
        transform.localScale = _baseScale * s;
        _lastScale = AccessibilitySettings.TextScale;
    }
}
