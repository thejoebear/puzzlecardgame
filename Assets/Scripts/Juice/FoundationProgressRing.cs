using UnityEngine;

/// <summary>
/// Soft ring on foundation progress milestones — mid-play only.
/// </summary>
public static class FoundationProgressRing
{
    public static void Play(Vector3 worldPos, float fill01)
    {
        int step = Mathf.Clamp(Mathf.RoundToInt(fill01 * 3f), 1, 3);
        ComboRingVfx.Ensure()?.Pulse(worldPos, step);
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + Vector3.up * (8f * step));
    }
}
