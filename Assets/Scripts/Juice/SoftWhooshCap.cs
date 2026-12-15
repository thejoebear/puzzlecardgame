using UnityEngine;

/// <summary>
/// Global soft voice-cap for whooshes — one whoosh voice across bright/deep
/// so layered mid-play helpers cannot mud the mix.
/// Clarity pass: longer shared gate so primary action SFX stay readable.
/// </summary>
public static class SoftWhooshCap
{
    private static float _nextAnyAt;
    private static float _nextBrightAt;
    private static float _nextDeepAt;

    /// <summary>Shared gate — any whoosh consumes both bright and deep budgets briefly.</summary>
    public static bool AllowAny(float cooldown = 0.42f)
    {
        if (Time.unscaledTime < _nextAnyAt) return false;
        _nextAnyAt = Time.unscaledTime + cooldown;
        return true;
    }

    public static bool AllowBright(float cooldown = 0.48f)
    {
        if (Time.unscaledTime < _nextAnyAt) return false;
        if (Time.unscaledTime < _nextBrightAt) return false;
        _nextBrightAt = Time.unscaledTime + cooldown;
        _nextAnyAt = Time.unscaledTime + Mathf.Min(cooldown, 0.36f);
        return true;
    }

    public static bool AllowDeep(float cooldown = 0.52f)
    {
        if (Time.unscaledTime < _nextAnyAt) return false;
        if (Time.unscaledTime < _nextDeepAt) return false;
        _nextDeepAt = Time.unscaledTime + cooldown;
        _nextAnyAt = Time.unscaledTime + Mathf.Min(cooldown, 0.38f);
        return true;
    }
}
