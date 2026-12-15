using UnityEngine;

/// <summary>
/// Combo-ring pulse on foundation cascade ticks — mid-play ladder amp.
/// </summary>
public static class CascadeRingPulse
{
    private static float _nextAt;

    public static void MaybePlay(Vector3 worldPos, int step)
    {
        if (step < 3) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.18f;
        ComboRingVfx.Ensure()?.Pulse(worldPos, Mathf.Clamp(step - 1, 1, 4));
    }
}
