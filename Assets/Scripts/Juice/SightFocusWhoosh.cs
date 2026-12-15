using UnityEngine;

/// <summary>
/// Extra bright whoosh layer when Sight reveals 3+ mysteries — mid-play only.
/// </summary>
public static class SightFocusWhoosh
{
    public static void MaybePlay(int revealCount)
    {
        // AbilityCastSight owns the Sight beat — bloom/haptic only on big fans.
        if (revealCount < 3) return;
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.45f, 0.35f);
        MobileHaptics.SoftSuccess();
    }
}
