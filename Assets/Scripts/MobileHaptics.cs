using UnityEngine;

/// <summary>
/// Mobile tactile feedback for Celestial Solitaire.
/// Conservative by design: Apple review punishes spammy Handheld.Vibrate on every flick.
/// Light/Medium stay no-ops until Core Haptics; only meaningful beats buzz.
/// </summary>
public static class MobileHaptics
{
    public const string PrefKey = "HapticsEnabled";

    private static float _nextAllowedAt;
    private const float MinInterval = 0.12f;

    private static bool _pendingEncore;
    private static float _encoreAt;
    private static float _encoreCooldown = 0.5f;

    public static bool Enabled
    {
        get => PlayerPrefs.GetInt(PrefKey, 1) != 0
               && PlayerPrefs.GetInt("ReducedMotion", 0) == 0;
        set
        {
            PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static void Light()
    {
        // Reserved for UIImpactFeedbackStyleLight / Core Haptics — no coarse vibrate.
    }

    public static void Medium()
    {
        // Reserved for UIImpactFeedbackStyleMedium.
    }

    public static void SoftSuccess()
    {
        // Soft successes (single foundation land, reveal) stay silent until Core Haptics.
        Light();
    }

    /// <summary>
    /// Mid-play foundation combo ladder. Buzz only once the streak is real (step &gt;= 1).
    /// </summary>
    public static void ComboStep(int step)
    {
        if (step < 1) { SoftSuccess(); return; }
        if (step == 1) { Pulse(0.28f); return; }
        if (step == 2) { Pulse(0.32f); return; }
        // 3+: pulse + short encore
        Pulse(0.28f);
        QueueEncore(0.14f, 0.4f);
    }

    public static void ClearStreak(int step)
    {
        Pulse(0.3f + Mathf.Min(step, 3) * 0.05f);
        if (step >= 1) QueueEncore(0.16f, 0.45f);
    }

    public static void CategoryClear()
    {
        Pulse(0.35f);
    }

    public static void Error()
    {
        Pulse(0.55f);
    }

    public static void WinCelebration()
    {
        Pulse(0.35f);
        QueueEncore(0.18f, 0.5f);
    }

    public static void Lose()
    {
        Pulse(0.45f);
    }

    public static void StarIgnite()
    {
        Pulse(0.25f);
    }

    public static void Anomaly()
    {
        Pulse(0.4f);
    }

    /// <summary>Rapid-tap mid-play ladder — buzz only once the chain is real.</summary>
    public static void RapidTap(int step)
    {
        if (step < 2) { SoftSuccess(); return; }
        if (step == 2) { Pulse(0.22f); return; }
        Pulse(0.26f);
        if (step >= 4) QueueEncore(0.12f, 0.35f);
    }

    /// <summary>
    /// Call from FeelFeedback.Update to fire queued encore buzzes.
    /// </summary>
    public static void Tick()
    {
        if (!_pendingEncore) return;
        if (Time.unscaledTime < _encoreAt) return;
        _pendingEncore = false;
        Pulse(_encoreCooldown);
    }

    private static void QueueEncore(float delaySeconds, float cooldownSeconds)
    {
        _pendingEncore = true;
        _encoreAt = Time.unscaledTime + delaySeconds;
        _encoreCooldown = cooldownSeconds;
    }

    private static void Pulse(float cooldownSeconds)
    {
        if (!Enabled) return;
        if (Time.unscaledTime < _nextAllowedAt) return;

#if UNITY_IOS && !UNITY_EDITOR
        Handheld.Vibrate();
#elif UNITY_ANDROID && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
        _nextAllowedAt = Time.unscaledTime + Mathf.Max(MinInterval, cooldownSeconds);
    }
}
