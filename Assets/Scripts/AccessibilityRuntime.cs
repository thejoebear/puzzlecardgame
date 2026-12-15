using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Applies text scale + high contrast to chrome UI (menus, HUD, settings).
/// Skips card faces / CardDisplay so board readability stays owned by layout/juice PRs.
/// </summary>
public class AccessibilityRuntime : MonoBehaviour
{
    public static AccessibilityRuntime Instance { get; private set; }

    private readonly Dictionary<int, float> _baseFontSizes = new Dictionary<int, float>();
    private readonly Dictionary<int, Color> _baseTmpColors = new Dictionary<int, Color>();
    private readonly Dictionary<int, Color> _baseImageColors = new Dictionary<int, Color>();
    private Image _contrastVeil;
    private float _lastAppliedScale = -1f;
    private bool _lastContrast;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        Ensure();
    }

    public static AccessibilityRuntime Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(AccessibilityRuntime));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<AccessibilityRuntime>();
        Instance.ApplyAll();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        AccessibilitySettings.Changed -= OnSettingsChanged;
        AccessibilitySettings.Changed += OnSettingsChanged;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        AccessibilitySettings.Changed -= OnSettingsChanged;
    }

    private void OnSettingsChanged() => ApplyAll();

    void LateUpdate()
    {
        // Cheap: re-apply when new TMP appears (runtime menus) or prefs drift.
        if (Time.frameCount % 30 != 0) return;
        float scale = AccessibilitySettings.TextScale;
        bool contrast = AccessibilitySettings.HighContrast;
        if (Mathf.Abs(scale - _lastAppliedScale) > 0.001f || contrast != _lastContrast)
            ApplyAll();
        else if (scale > 1.001f || contrast)
            ApplyTextScale(scale);
    }

    public void ApplyAll()
    {
        ApplyTextScale(AccessibilitySettings.TextScale);
        ApplyHighContrast(AccessibilitySettings.HighContrast);
        ApplyReducedMotionChrome(AccessibilitySettings.ReducedMotion);
        _lastAppliedScale = AccessibilitySettings.TextScale;
        _lastContrast = AccessibilitySettings.HighContrast;
    }

    private void ApplyReducedMotionChrome(bool reduced)
    {
        foreach (var juice in FindObjectsByType<UIButtonJuice>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (juice == null) continue;
            if (reduced) juice.SetPulse(false);
            juice.enabled = !reduced;
        }

        foreach (var tilt in FindObjectsByType<TiltParallax>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tilt != null) tilt.enabled = !reduced;
        }

        foreach (var parallax in FindObjectsByType<ParallaxLayer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (parallax != null) parallax.enabled = !reduced;
        }
    }

    private void ApplyTextScale(float scale)
    {
        foreach (var tmp in FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tmp == null || ShouldSkipText(tmp.transform)) continue;
            int id = tmp.GetInstanceID();
            if (!_baseFontSizes.ContainsKey(id))
                _baseFontSizes[id] = tmp.fontSize;
            tmp.fontSize = _baseFontSizes[id] * scale;
        }
    }

    private void ApplyHighContrast(bool enabled)
    {
        EnsureContrastVeil(enabled);

        foreach (var tmp in FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tmp == null || ShouldSkipText(tmp.transform)) continue;
            int id = tmp.GetInstanceID();
            if (!_baseTmpColors.ContainsKey(id))
                _baseTmpColors[id] = tmp.color;

            if (enabled)
            {
                Color c = _baseTmpColors[id];
                // Push toward high-luminance readable white while keeping a hint of hue.
                float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                Color boosted = Color.Lerp(c, Color.white, lum < 0.65f ? 0.85f : 0.35f);
                boosted.a = Mathf.Max(c.a, 0.95f);
                tmp.color = boosted;
            }
            else
            {
                tmp.color = _baseTmpColors[id];
            }
        }

        // Dim translucent chrome panels so white text pops (menus / settings only).
        string[] chrome = { "SettingsPanel", "MenuPanel", "MainMenuPanel", "CreditsPanel", "HowToPlayOverlay" };
        foreach (string name in chrome)
        {
            var go = GameObject.Find(name);
            if (go == null) continue;
            foreach (var img in go.GetComponentsInChildren<Image>(true))
            {
                if (img == null || img.sprite != null && img.type == Image.Type.Simple && img.color.a < 0.15f)
                    continue;
                // Only darken large panel backgrounds (near-full alpha dark blues).
                if (img.color.a < 0.5f) continue;
                int id = img.GetInstanceID();
                if (!_baseImageColors.ContainsKey(id))
                    _baseImageColors[id] = img.color;

                if (enabled)
                {
                    Color baseC = _baseImageColors[id];
                    img.color = new Color(
                        Mathf.Min(baseC.r, 0.06f),
                        Mathf.Min(baseC.g, 0.08f),
                        Mathf.Min(baseC.b, 0.12f),
                        Mathf.Max(baseC.a, 0.96f));
                }
                else
                {
                    img.color = _baseImageColors[id];
                }
            }
        }
    }

    private void EnsureContrastVeil(bool enabled)
    {
        if (!enabled)
        {
            if (_contrastVeil != null) _contrastVeil.gameObject.SetActive(false);
            return;
        }

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        if (_contrastVeil == null)
        {
            var go = new GameObject("HighContrastVeil", typeof(RectTransform), typeof(Image), typeof(CanvasRenderer));
            go.transform.SetParent(canvas.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _contrastVeil = go.GetComponent<Image>();
            _contrastVeil.raycastTarget = false;
            _contrastVeil.color = new Color(0f, 0f, 0f, 0.22f);
        }

        _contrastVeil.gameObject.SetActive(true);
        _contrastVeil.transform.SetSiblingIndex(0);
    }

    private static bool ShouldSkipText(Transform t)
    {
        while (t != null)
        {
            if (t.GetComponent<CardDisplay>() != null) return true;
            // Card prefab roots often named Card_* / CardDisplay
            string n = t.name;
            if (n.StartsWith("Card") && (n.Contains("Display") || n.Contains("(") || n == "Card"))
                return true;
            t = t.parent;
        }
        return false;
    }
}
