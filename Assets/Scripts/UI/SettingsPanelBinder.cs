using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Wires SettingsPanel children by name so sliders/toggles work without Inspector rebinding.
/// Adds How to Play, privacy blurb, and optional reset progress.
/// </summary>
public class SettingsPanelBinder : MonoBehaviour
{
    private Slider musicSlider;
    private Slider sfxSlider;
    private Toggle batteryToggle;
    private bool bound;
    private float resetArmedUntil;

    void OnEnable()
    {
        BindIfNeeded();
        SyncFromSave();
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

        EnsureExtraControls();
        bound = true;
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

        Transform streakBlurb = transform.Find("DailyStreakBlurb");
        if (streakBlurb != null)
        {
            TextMeshProUGUI tmp = streakBlurb.GetComponent<TextMeshProUGUI>();
            if (tmp != null) tmp.text = BuildDailyStreakLine();
        }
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

    private void EnsureExtraControls()
    {
        if (transform.Find("HowToPlayButton") == null)
            CreateTextButton("HowToPlayButton", new Vector2(0.5f, 0.18f), "HOW TO PLAY", OpenHowToPlay);

        if (transform.Find("ResetProgressButton") == null)
            CreateTextButton("ResetProgressButton", new Vector2(0.5f, 0.08f), "RESET PROGRESS", ConfirmReset);

        if (transform.Find("DailyStreakBlurb") == null)
        {
            GameObject go = new GameObject("DailyStreakBlurb", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 58f);
            rt.sizeDelta = new Vector2(640f, 52f);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = 14f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.85f, 0.9f, 1f, 0.85f);
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
            tmp.text = BuildDailyStreakLine();
        }

        if (transform.Find("PrivacyBlurb") == null)
        {
            GameObject go = new GameObject("PrivacyBlurb", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 12f);
            rt.sizeDelta = new Vector2(640f, 40f);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = 14f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.8f, 0.85f, 0.95f, 0.7f);
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
            tmp.text = "Privacy: no ads, no tracking, no account. Progress stays on this device.\nSupport: " + CreditsPanelBinder.SupportHandle;
        }
    }

    private static string BuildDailyStreakLine()
    {
        if (ProgressionManager.Instance == null)
            return "Daily Archive streak: —";
        ProgressionManager.Instance.ExpireBrokenDailyStreak();
        int streak = ProgressionManager.Instance.GetDailyStreak();
        int best = ProgressionManager.Instance.GetBestDailyStreak();
        int voids = ProgressionManager.Instance.GetVoidClears();
        bool cleared = ProgressionManager.Instance.HasClearedDailyToday();
        string status = cleared ? "cleared today" : (streak > 0 ? "at risk" : "ready");
        string line = $"Daily streak {streak} · best {best} · Void clears {voids} · {status}";
        if (voids == 3) line += " · Void Triad";
        else if (voids == 7) line += " · Void Week";
        else if (voids > 0 && voids % 7 == 0) line += $" · Void×{voids / 7}";
        if (!cleared && streak > 0)
        {
            int hours = DailyChallengeManager.HoursUntilLocalMidnight();
            if (hours <= 6) line += $" · {DailyChallengeManager.StreakClockLabel()} to midnight";
        }
        int daysToVoid = DailyChallengeManager.DaysUntilNextVoid();
        string voidTease = DailyRetentionCopy.UpcomingVoidTease();
        if (!string.IsNullOrEmpty(voidTease))
        {
            line += $" · {voidTease}";
            if (!cleared && daysToVoid == 1) line += " — prepare";
        }
        else if (daysToVoid == 0) line += " · Void today";
        else if (daysToVoid <= 3) line += $" · Void in {daysToVoid}d";
        if (DailyChallengeManager.Instance != null)
        {
            string upcoming = DailyChallengeManager.Instance.BuildUpcomingModesLine(3);
            if (!string.IsNullOrEmpty(upcoming))
                line += "\n" + upcoming;
            string week = DailyChallengeManager.Instance.BuildWeekCalendarLine();
            if (!string.IsNullOrEmpty(week))
                line += "\n" + week;
        }
        return line;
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
            PlayFeedbackToast.Ensure()?.Show("Tap RESET PROGRESS again to confirm wipe.");
            return;
        }

        resetArmedUntil = 0f;
        ProgressionManager.Instance.ResetAllProgress();
        PlayFeedbackToast.Ensure()?.Show("Progress reset. Fresh stars await.");
        SyncFromSave();
        if (AbilitySystem.Instance != null) AbilitySystem.Instance.UpdateHUDCoins();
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

    private void CreateTextButton(string name, Vector2 anchor, string label, UnityEngine.Events.UnityAction action)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(transform, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.sizeDelta = new Vector2(260f, 44f);
        rt.anchoredPosition = Vector2.zero;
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
    }
}
