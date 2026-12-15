using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Wires SettingsPanel children by name and injects accessibility controls at runtime
/// so cloud/editor-less builds stay usable without prefab rebinding.
/// </summary>
public class SettingsPanelBinder : MonoBehaviour
{
    private Slider musicSlider;
    private Slider sfxSlider;
    private Toggle batteryToggle;
    private Toggle reducedMotionToggle;
    private Toggle highContrastToggle;
    private Toggle hapticsToggle;
    private TextMeshProUGUI textScaleLabel;
    private bool bound;
    private float resetArmedUntil;

    void OnEnable()
    {
        BindIfNeeded();
        SyncFromSave();
        AccessibilityRuntime.Ensure()?.ApplyAll();
    }

    private void BindIfNeeded()
    {
        if (bound) return;

        musicSlider = FindSlider("MusicSlider");
        sfxSlider = FindSlider("SFXSlider");
        batteryToggle = FindToggle("BatterySaverToggle");

        if (musicSlider != null)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
            musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
        }
        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }
        if (batteryToggle != null)
        {
            batteryToggle.onValueChanged.RemoveListener(OnBatteryChanged);
            batteryToggle.onValueChanged.AddListener(OnBatteryChanged);
        }

        EnsureAccessibilityControls();
        EnsureExtraControls();
        PolishBackButton();
        if (GetComponent<SettingsFocusOrder>() == null)
            gameObject.AddComponent<SettingsFocusOrder>();
        GetComponent<SettingsFocusOrder>()?.Apply();
        SettingsScrollEnabler.Ensure(gameObject);
        HighContrastToggleVisual.AttachUnder(transform);
        bound = true;
    }

    private void PolishBackButton()
    {
        Transform back = transform.Find("BackButton") ?? FindDeep(transform, "BackButton");
        if (back == null) return;

        var label = back.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null && string.IsNullOrWhiteSpace(label.text))
            label.text = "BACK";

        RectTransform rt = back as RectTransform;
        if (rt != null)
        {
            // Stretch-layout buttons often report 0 sizeDelta — pad with a hit proxy instead.
            if (rt.rect.height > 1f && rt.rect.height < 52f)
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 56f);
            if (rt.rect.width > 1f && rt.rect.width < 140f)
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 160f);
        }

        EnsureHitSlop(back as RectTransform, 12f);
    }

    private static void EnsureHitSlop(RectTransform target, float pad)
    {
        if (target == null) return;
        if (target.Find("HitSlop") != null) return;
        var go = new GameObject("HitSlop", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(target, false);
        go.transform.SetAsFirstSibling();
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-pad, -pad);
        rt.offsetMax = new Vector2(pad, pad);
        var img = go.GetComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.001f);
        img.raycastTarget = true;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    private void SyncFromSave()
    {
        float music = 0.75f;
        float sfx = 0.75f;
        if (ProgressionManager.Instance != null)
        {
            var data = ProgressionManager.Instance.GetSaveData();
            music = data.musicVolume;
            sfx = data.sfxVolume;
        }

        if (musicSlider != null) musicSlider.SetValueWithoutNotify(music);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sfx);
        if (batteryToggle != null)
            batteryToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt("BatterySaver", 0) == 1);
        if (reducedMotionToggle != null)
            reducedMotionToggle.SetIsOnWithoutNotify(AccessibilitySettings.ReducedMotion);
        if (highContrastToggle != null)
            highContrastToggle.SetIsOnWithoutNotify(AccessibilitySettings.HighContrast);
        if (hapticsToggle != null)
            hapticsToggle.SetIsOnWithoutNotify(AccessibilitySettings.HapticsEnabled);
        RefreshTextScaleLabel();
    }

    private void OnMusicChanged(float v)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(v);
    }

    private void OnSfxChanged(float v)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetSFXVolume(v);
    }

    private void OnBatteryChanged(bool on)
    {
        MainMenuManager menu = Object.FindAnyObjectByType<MainMenuManager>();
        if (menu != null) menu.ToggleBatterySaver(on);
        else
        {
            Application.targetFrameRate = on ? 30 : 60;
            PlayerPrefs.SetInt("BatterySaver", on ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    private void EnsureAccessibilityControls()
    {
        if (transform.Find("A11ySection") != null || transform.Find("Content/A11ySection") != null)
            return;

        Transform content = transform.Find("Content");
        Transform parent = content != null ? content : transform;

        GameObject section = new GameObject("A11ySection", typeof(RectTransform), typeof(LayoutElement));
        section.transform.SetParent(parent, false);
        // Sit after battery / audio rows inside the vertical layout when present.
        if (content != null)
            section.transform.SetAsLastSibling();

        RectTransform srt = section.GetComponent<RectTransform>();
        LayoutElement le = section.GetComponent<LayoutElement>();
        le.minHeight = 210f;
        le.preferredHeight = 220f;
        le.flexibleWidth = 1f;
        srt.sizeDelta = new Vector2(360f, 220f);

        if (content == null)
        {
            // Prefab without Content: dock below existing chrome.
            srt.anchorMin = new Vector2(0.5f, 0.28f);
            srt.anchorMax = new Vector2(0.5f, 0.28f);
            srt.anchoredPosition = Vector2.zero;
            srt.sizeDelta = new Vector2(620f, 220f);
        }

        CreateSectionTitle(section.transform, "ACCESSIBILITY");

        reducedMotionToggle = CreateToggle(section.transform, "ReducedMotionToggle",
            new Vector2(0f, 55f), "REDUCED MOTION", AccessibilitySettings.ReducedMotion, v =>
            {
                AccessibilitySettings.ReducedMotion = v;
            });

        highContrastToggle = CreateToggle(section.transform, "HighContrastToggle",
            new Vector2(0f, 10f), "HIGH CONTRAST", AccessibilitySettings.HighContrast, v =>
            {
                AccessibilitySettings.HighContrast = v;
            });

        hapticsToggle = CreateToggle(section.transform, "HapticsToggle",
            new Vector2(0f, -35f), "HAPTICS", AccessibilitySettings.HapticsEnabled, v =>
            {
                AccessibilitySettings.HapticsEnabled = v;
            });

        CreateTextButton(section.transform, "TextScaleButton", new Vector2(0.5f, 0.08f),
            AccessibilitySettings.TextScaleLabel(), () =>
            {
                AccessibilitySettings.CycleTextScale();
                RefreshTextScaleLabel();
            }, new Vector2(280f, 44f));

        var labelTf = section.transform.Find("TextScaleButton/Label");
        if (labelTf != null) textScaleLabel = labelTf.GetComponent<TextMeshProUGUI>();

        // Grow Content so a11y rows aren't clipped by the 500px prefab box.
        if (content != null)
        {
            RectTransform crt = content as RectTransform;
            if (crt != null && crt.sizeDelta.y < 720f)
                crt.sizeDelta = new Vector2(crt.sizeDelta.x, 720f);
        }
    }

    private void RefreshTextScaleLabel()
    {
        if (textScaleLabel != null)
            textScaleLabel.text = AccessibilitySettings.TextScaleLabel();
        else
        {
            var t = transform.Find("A11ySection/TextScaleButton/Label");
            if (t != null)
            {
                textScaleLabel = t.GetComponent<TextMeshProUGUI>();
                if (textScaleLabel != null)
                    textScaleLabel.text = AccessibilitySettings.TextScaleLabel();
            }
        }
    }

    private void EnsureExtraControls()
    {
        Transform content = transform.Find("Content");
        Transform host = content != null ? content : transform;

        if (transform.Find("HowToPlayButton") == null && transform.Find("Content/HowToPlayButton") == null)
        {
            CreateTextButton(host, "HowToPlayButton", content != null ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0.16f),
                "HOW TO PLAY", OpenHowToPlay, new Vector2(280f, 44f));
            if (content != null)
            {
                var ht = host.Find("HowToPlayButton") as RectTransform;
                if (ht != null)
                {
                    var le = ht.gameObject.AddComponent<LayoutElement>();
                    le.minHeight = 44f;
                    le.preferredHeight = 44f;
                }
            }
        }

        if (transform.Find("ResetProgressButton") == null && transform.Find("Content/ResetProgressButton") == null)
        {
            CreateTextButton(host, "ResetProgressButton", content != null ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0.07f),
                "RESET PROGRESS", ConfirmReset, new Vector2(280f, 44f));
            if (content != null)
            {
                var rt = host.Find("ResetProgressButton") as RectTransform;
                if (rt != null)
                {
                    var le = rt.gameObject.AddComponent<LayoutElement>();
                    le.minHeight = 44f;
                    le.preferredHeight = 44f;
                }
            }
        }

        if (transform.Find("PrivacyBlurb") == null)
        {
            GameObject go = new GameObject("PrivacyBlurb", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 10f);
            rt.sizeDelta = new Vector2(640f, 40f);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = 13f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.8f, 0.85f, 0.95f, 0.7f);
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
            tmp.text = "Privacy: no ads, no tracking, no account. Progress stays on this device.";
        }
    }

    private void OpenHowToPlay()
    {
        HowToPlayOverlay.Ensure()?.Show(markSeen: true);
    }

    private void ConfirmReset()
    {
        if (ProgressionManager.Instance == null) return;
        if (Time.unscaledTime > resetArmedUntil)
        {
            resetArmedUntil = Time.unscaledTime + 3.5f;
            SetResetArmedLabel(true);
            return;
        }

        resetArmedUntil = 0f;
        ProgressionManager.Instance.ResetAllProgress();
        SetResetArmedLabel(false);
        SyncFromSave();
        if (AbilitySystem.Instance != null) AbilitySystem.Instance.UpdateHUDCoins();
    }

    private void SetResetArmedLabel(bool armed)
    {
        var t = transform.Find("ResetProgressButton/Label");
        if (t == null) return;
        var tmp = t.GetComponent<TextMeshProUGUI>();
        if (tmp == null) return;
        tmp.text = armed ? "TAP AGAIN TO WIPE" : "RESET PROGRESS";
    }

    private static void CreateSectionTitle(Transform parent, string title)
    {
        GameObject go = new GameObject("A11yTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -2f);
        rt.sizeDelta = new Vector2(400f, 28f);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = title;
        tmp.fontSize = 16f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.75f, 0.85f, 1f, 0.9f);
        tmp.raycastTarget = false;
    }

    private Toggle CreateToggle(Transform parent, string name, Vector2 anchoredPos, string label,
        bool initial, UnityEngine.Events.UnityAction<bool> onChanged)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(520f, 36f);
        rt.anchoredPosition = anchoredPos;

        GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(go.transform, false);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.5f);
        bgRt.anchorMax = new Vector2(0f, 0.5f);
        bgRt.pivot = new Vector2(0f, 0.5f);
        bgRt.anchoredPosition = new Vector2(8f, 0f);
        bgRt.sizeDelta = new Vector2(28f, 28f);
        bg.GetComponent<Image>().color = new Color(0.15f, 0.2f, 0.32f, 1f);

        GameObject check = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
        check.transform.SetParent(bg.transform, false);
        RectTransform cRt = check.GetComponent<RectTransform>();
        cRt.anchorMin = Vector2.zero;
        cRt.anchorMax = Vector2.one;
        cRt.offsetMin = new Vector2(4f, 4f);
        cRt.offsetMax = new Vector2(-4f, -4f);
        check.GetComponent<Image>().color = new Color(0.45f, 0.85f, 1f, 1f);

        GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(go.transform, false);
        RectTransform lRt = labelGo.GetComponent<RectTransform>();
        lRt.anchorMin = new Vector2(0f, 0f);
        lRt.anchorMax = new Vector2(1f, 1f);
        lRt.offsetMin = new Vector2(48f, 0f);
        lRt.offsetMax = new Vector2(-8f, 0f);
        TextMeshProUGUI tmp = labelGo.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 18f;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        Toggle toggle = go.GetComponent<Toggle>();
        toggle.targetGraphic = bg.GetComponent<Image>();
        toggle.graphic = check.GetComponent<Image>();
        toggle.isOn = initial;
        toggle.onValueChanged.AddListener(onChanged);
        return toggle;
    }

    private Slider FindSlider(string name)
    {
        Transform t = transform.Find(name);
        if (t == null)
        {
            foreach (var s in GetComponentsInChildren<Slider>(true))
                if (s.name == name) return s;
            return null;
        }
        return t.GetComponent<Slider>();
    }

    private Toggle FindToggle(string name)
    {
        Transform t = transform.Find(name);
        if (t == null)
        {
            foreach (var s in GetComponentsInChildren<Toggle>(true))
                if (s.name == name) return s;
            return null;
        }
        return t.GetComponent<Toggle>();
    }

    private void CreateTextButton(Transform parent, string name, Vector2 anchor, string label,
        UnityEngine.Events.UnityAction action, Vector2? size = null)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        bool inLayout = parent != null && parent.GetComponent<LayoutGroup>() != null;
        if (inLayout)
        {
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size ?? new Vector2(0f, 44f);
            rt.anchoredPosition = Vector2.zero;
        }
        else
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = size ?? new Vector2(260f, 44f);
            rt.anchoredPosition = Vector2.zero;
        }
        go.GetComponent<Image>().color = new Color(0.2f, 0.28f, 0.42f, 0.95f);
        go.GetComponent<Button>().onClick.AddListener(action);

        GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        RectTransform trt = textGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 18f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
    }

    public static void AttachTo(GameObject settingsPanel)
    {
        if (settingsPanel == null) return;
        if (settingsPanel.GetComponent<SettingsPanelBinder>() == null)
            settingsPanel.AddComponent<SettingsPanelBinder>();
        ChromeSafeAreaBootstrap.EnsureOn(settingsPanel);
    }
}
