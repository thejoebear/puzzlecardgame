using UnityEngine;

/// <summary>
/// Extra ring + shimmer encore on Nebula engage — cosmic vs Sight/Pull.
/// </summary>
public static class NebulaRingEncore
{
    public static void Play(Vector3 worldPos)
    {
        ComboRingVfx.Ensure()?.Pulse(worldPos + Vector3.up * 12f, 2);
        CelestialVFXManager.Ensure()?.PlayRevealShimmer(worldPos);
        CelestialVFXManager.Ensure()?.PlayFocusEffect(worldPos + Vector3.up * 28f);
    }
}
