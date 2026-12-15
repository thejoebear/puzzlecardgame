using UnityEngine;

/// <summary>
/// Soft ring when cascade finale bloom fires — mid-play ladder peak.
/// </summary>
public static class FoundationCascadeFinaleRing
{
    public static void MaybePlay(Vector3 worldPos, int step)
    {
        if (step < 6) return;
        ComboRingVfx.Ensure()?.Pulse(worldPos, 3);
    }
}
