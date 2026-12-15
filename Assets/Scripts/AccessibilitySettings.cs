using System;
using UnityEngine;

/// <summary>
/// Central PlayerPrefs for accessibility. Juice reads ReducedMotion / HapticsEnabled
/// without needing a hard dependency on this assembly surface.
/// </summary>
public static class AccessibilitySettings
{
    public const string ReducedMotionKey = "ReducedMotion";
    public const string TextScaleKey = "TextScale";
    public const string HighContrastKey = "HighContrast";
    public const string HapticsKey = "HapticsEnabled";

    public const float TextScaleDefault = 1f;
    public const float TextScaleLarge = 1.15f;
    public const float TextScaleExtraLarge = 1.3f;

    public static event Action Changed;

    public static bool ReducedMotion
    {
        get => PlayerPrefs.GetInt(ReducedMotionKey, 0) == 1;
        set
        {
            int v = value ? 1 : 0;
            if (PlayerPrefs.GetInt(ReducedMotionKey, 0) == v) return;
            PlayerPrefs.SetInt(ReducedMotionKey, v);
            PlayerPrefs.Save();
            Notify();
        }
    }

    public static float TextScale
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(TextScaleKey, TextScaleDefault), 1f, 1.5f);
        set
        {
            float v = Mathf.Clamp(value, 1f, 1.5f);
            if (Mathf.Abs(PlayerPrefs.GetFloat(TextScaleKey, TextScaleDefault) - v) < 0.001f) return;
            PlayerPrefs.SetFloat(TextScaleKey, v);
            PlayerPrefs.Save();
            Notify();
        }
    }

    public static bool HighContrast
    {
        get => PlayerPrefs.GetInt(HighContrastKey, 0) == 1;
        set
        {
            int v = value ? 1 : 0;
            if (PlayerPrefs.GetInt(HighContrastKey, 0) == v) return;
            PlayerPrefs.SetInt(HighContrastKey, v);
            PlayerPrefs.Save();
            Notify();
        }
    }

    public static bool HapticsEnabled
    {
        get => PlayerPrefs.GetInt(HapticsKey, 1) == 1;
        set
        {
            int v = value ? 1 : 0;
            if (PlayerPrefs.GetInt(HapticsKey, 1) == v) return;
            PlayerPrefs.SetInt(HapticsKey, v);
            PlayerPrefs.Save();
            Notify();
        }
    }

    public static void CycleTextScale()
    {
        float current = TextScale;
        if (current < 1.08f) TextScale = TextScaleLarge;
        else if (current < 1.22f) TextScale = TextScaleExtraLarge;
        else TextScale = TextScaleDefault;
    }

    public static string TextScaleLabel()
    {
        float s = TextScale;
        if (s >= 1.22f) return "TEXT SIZE · XL";
        if (s >= 1.08f) return "TEXT SIZE · LARGE";
        return "TEXT SIZE · STANDARD";
    }

    /// <summary>0 when Reduced Motion is on, else 1 — for chrome animation durations.</summary>
    public static float MotionScale => ReducedMotion ? 0f : 1f;

    /// <summary>Snap duration helper for UI tweens (keeps SFX callers untouched).</summary>
    public static float MotionDuration(float seconds) => ReducedMotion ? 0f : seconds;

    private static void Notify()
    {
        MirrorToSaveData();
        Changed?.Invoke();
        AccessibilityRuntime.Ensure()?.ApplyAll();
        NotifyFeelFeedbackIfPresent();
    }

    /// <summary>Optional SaveData mirror; PlayerPrefs stay canonical for juice.</summary>
    public static void MirrorToSaveData()
    {
        if (ProgressionManager.Instance == null) return;
        var data = ProgressionManager.Instance.GetSaveData();
        if (data == null) return;
        data.reducedMotion = ReducedMotion;
        data.highContrast = HighContrast;
        data.hapticsEnabled = HapticsEnabled;
        data.textScale = TextScale;
        ProgressionManager.Instance.SaveProgress();
    }

    /// <summary>Hydrate PlayerPrefs from SaveData when prefs are untouched (fresh device restore).</summary>
    public static void HydrateFromSaveDataIfNeeded()
    {
        if (ProgressionManager.Instance == null) return;
        var data = ProgressionManager.Instance.GetSaveData();
        if (data == null) return;

        if (!PlayerPrefs.HasKey(ReducedMotionKey) && data.reducedMotion)
            PlayerPrefs.SetInt(ReducedMotionKey, 1);
        if (!PlayerPrefs.HasKey(HighContrastKey) && data.highContrast)
            PlayerPrefs.SetInt(HighContrastKey, 1);
        if (!PlayerPrefs.HasKey(HapticsKey) && !data.hapticsEnabled)
            PlayerPrefs.SetInt(HapticsKey, 0);
        if (!PlayerPrefs.HasKey(TextScaleKey) && data.textScale > 1.01f)
            PlayerPrefs.SetFloat(TextScaleKey, data.textScale);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Soft notify so juice's FeelFeedback can re-read ReducedMotion without a hard compile dep.
    /// </summary>
    private static void NotifyFeelFeedbackIfPresent()
    {
        var feelType = Type.GetType("FeelFeedback")
            ?? Type.GetType("FeelFeedback, Assembly-CSharp");
        if (feelType == null) return;
        var ensure = feelType.GetMethod("Ensure", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        object instance = ensure != null ? ensure.Invoke(null, null) : null;
        if (instance == null)
        {
            var prop = feelType.GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            instance = prop?.GetValue(null);
        }
        if (instance == null) return;
        var apply = feelType.GetMethod("ApplyReducedMotionPrefs", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        apply?.Invoke(instance, null);
    }
}
