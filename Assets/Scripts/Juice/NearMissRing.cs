using UnityEngine;

/// <summary>
/// Soft ring when near-miss rejecting with valid targets present — mid-play only.
/// </summary>
public static class NearMissRing
{
    public static void Play(Vector3 worldPos)
    {
        ComboRingVfx.Ensure()?.Pulse(worldPos, 1);
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + Vector3.up * 14f);
    }
}
