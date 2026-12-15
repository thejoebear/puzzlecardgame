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

    private static readonly string[] ChromePanelNames =
    {
        "SettingsPanel",
        "MenuPanel",
        "MainMenuPanel",
        "CreditsPanel",
        "HowToPlayOverlay",
        "LevelSelectPanel",
        "JournalPanel",
        "AbilityBar",
        // End-of-run panels: high-impact contrast for continue/retry CTAs
        "VictoryPanel",
        "GameOverPanel"
    };

    private readonly Dictionary<int, float> _baseFontSizes = new Dictionary<int, float>();
    private readonly Dictionary<int, Color> _baseTmpColors = new Dictionary<int, Color>();
    private readonly Dictionary<int, Color> _baseImageColors = new Dictionary<int, Color>();
    private readonly Dictionary<int, float> _baseOutlineWidths = new Dictionary<int, float>();
    private readonly Dictionary<int, Color> _baseOutlineColors = new Dictionary<int, Color>();
    private readonly Dictionary<int, bool> _animatorWasEnabled = new Dictionary<int, bool>();
    private readonly Dictionary<int, ColorBlock> _baseSelectableColors = new Dictionary<int, ColorBlock>();
    private Image _contrastVeil;
    private float _lastAppliedScale = -1f;
    private bool _lastContrast;
    private bool _lastReduced;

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
        AccessibilitySettings.HydrateFromSaveDataIfNeeded();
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
        bool reduced = AccessibilitySettings.ReducedMotion;
        if (Mathf.Abs(scale - _lastAppliedScale) > 0.001f || contrast != _lastContrast || reduced != _lastReduced)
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
        _lastReduced = AccessibilitySettings.ReducedMotion;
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

        // Freeze chrome Animators (menu pulses, etc.) without touching card Animators under CardDisplay.
        foreach (var anim in FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (anim == null || ShouldSkipText(anim.transform)) continue;
            int id = anim.GetInstanceID();
            if (!_animatorWasEnabled.ContainsKey(id))
                _animatorWasEnabled[id] = anim.enabled;

            if (reduced)
            {
                anim.enabled = false;
                anim.speed = 0f;
            }
            else
            {
                anim.enabled = _animatorWasEnabled[id];
                anim.speed = 1f;
            }
        }

        // Pause particle systems that live under chrome panels only (leave board/juice VFX alone).
        foreach (GameObject chrome in EnumerateChromePanels())
        {
            if (chrome == null) continue;
            foreach (var ps in chrome.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (ps == null) continue;
                if (reduced)
                {
                    if (ps.isPlaying) ps.Pause(true);
                    var main = ps.main;
                    main.simulationSpeed = 0f;
                }
                else
                {
                    var main = ps.main;
                    main.simulationSpeed = 1f;
                    if (ps.isPaused) ps.Play(true);
                }
            }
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
            if (!_baseOutlineWidths.ContainsKey(id))
                _baseOutlineWidths[id] = tmp.outlineWidth;
            if (!_baseOutlineColors.ContainsKey(id))
                _baseOutlineColors[id] = tmp.outlineColor;

            if (enabled)
            {
                Color c = _baseTmpColors[id];
                float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                // Stronger lift than batch 1 so dim navy labels clear WCAG-ish contrast on dark panels.
                Color boosted = Color.Lerp(c, Color.white, lum < 0.7f ? 0.92f : 0.45f);
                boosted.a = Mathf.Max(c.a, 0.98f);
                tmp.color = boosted;
                tmp.outlineWidth = Mathf.Max(_baseOutlineWidths[id], 0.22f);
                tmp.outlineColor = new Color(0f, 0f, 0f, 0.85f);
            }
            else
            {
                tmp.color = _baseTmpColors[id];
                tmp.outlineWidth = _baseOutlineWidths[id];
                tmp.outlineColor = _baseOutlineColors[id];
            }
        }

        foreach (GameObject go in EnumerateChromePanels())
        {
            if (go == null) continue;
            foreach (var img in go.GetComponentsInChildren<Image>(true))
            {
                if (img == null) continue;
                if (img.color.a < 0.35f) continue;
                // Skip tiny icons / checkmarks.
                RectTransform rt = img.rectTransform;
                if (rt != null && rt.rect.width > 0f && rt.rect.width < 40f && rt.rect.height < 40f)
                    continue;

                int id = img.GetInstanceID();
                if (!_baseImageColors.ContainsKey(id))
                    _baseImageColors[id] = img.color;

                if (enabled)
                {
                    Color baseC = _baseImageColors[id];
                    img.color = new Color(
                        Mathf.Min(baseC.r, 0.04f),
                        Mathf.Min(baseC.g, 0.05f),
                        Mathf.Min(baseC.b, 0.09f),
                        Mathf.Max(baseC.a, 0.97f));
                }
                else
                {
                    img.color = _baseImageColors[id];
                }
            }

            // Selectable contrast: force readable button colors when high contrast is on.
            foreach (var selectable in go.GetComponentsInChildren<Selectable>(true))
            {
                if (selectable == null) continue;
                int sid = selectable.GetInstanceID();
                if (!_baseSelectableColors.ContainsKey(sid))
                    _baseSelectableColors[sid] = selectable.colors;

                if (enabled)
                {
                    var colors = _baseSelectableColors[sid];
                    colors.normalColor = Color.Lerp(colors.normalColor, Color.white, 0.65f);
                    colors.highlightedColor = Color.white;
                    colors.pressedColor = new Color(0.85f, 0.9f, 1f, 1f);
                    colors.selectedColor = Color.white;
                    colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
                    colors.colorMultiplier = Mathf.Max(colors.colorMultiplier, 1f);
                    selectable.colors = colors;
                }
                else
                {
                    selectable.colors = _baseSelectableColors[sid];
                }
            }

            ApplySliderContrast(go, enabled);
        }
    }

    private readonly Dictionary<int, Color> _baseSliderFill = new Dictionary<int, Color>();
    private readonly Dictionary<int, Color> _baseSliderBg = new Dictionary<int, Color>();

    private void ApplySliderContrast(GameObject root, bool enabled)
    {
        foreach (var slider in root.GetComponentsInChildren<Slider>(true))
        {
            if (slider == null) continue;
            Image fill = slider.fillRect != null ? slider.fillRect.GetComponent<Image>() : null;
            Image bg = null;
            Transform bgT = slider.transform.Find("Background")
                ?? slider.transform.Find("Slider/Background");
            if (bgT != null) bg = bgT.GetComponent<Image>();

            if (fill != null)
            {
                int id = fill.GetInstanceID();
                if (!_baseSliderFill.ContainsKey(id)) _baseSliderFill[id] = fill.color;
                fill.color = enabled
                    ? new Color(0.55f, 0.95f, 1f, 1f)
                    : _baseSliderFill[id];
            }
            if (bg != null)
            {
                int id = bg.GetInstanceID();
                if (!_baseSliderBg.ContainsKey(id)) _baseSliderBg[id] = bg.color;
                bg.color = enabled
                    ? new Color(0.12f, 0.14f, 0.18f, 1f)
                    : _baseSliderBg[id];
            }
        }
    }

    private static IEnumerable<GameObject> EnumerateChromePanels()
    {
        var seen = new HashSet<int>();
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas == null) continue;
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                foreach (string name in ChromePanelNames)
                {
                    if (t.name != name) continue;
                    int id = t.GetInstanceID();
                    if (!seen.Add(id)) continue;
                    yield return t.gameObject;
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
            _contrastVeil.color = new Color(0f, 0f, 0f, 0.28f);
        }

        _contrastVeil.gameObject.SetActive(true);
        _contrastVeil.transform.SetSiblingIndex(0);
    }

    private static bool ShouldSkipText(Transform t)
    {
        while (t != null)
        {
            if (t.GetComponent<CardDisplay>() != null) return true;
            string n = t.name;
            if (n.StartsWith("Card") && (n.Contains("Display") || n.Contains("(") || n == "Card"))
                return true;
            t = t.parent;
        }
        return false;
    }
}
