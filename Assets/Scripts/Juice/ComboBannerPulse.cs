using UnityEngine;

/// <summary>
/// Soft spark behind numeric combo banner when shown — mid-play only, no copy change.
/// </summary>
public static class ComboBannerPulse
{
    public static void Play(Vector3 worldPos)
    {
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + Vector3.up * 20f);
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + Vector3.left * 18f);
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + Vector3.right * 18f);
    }
}
