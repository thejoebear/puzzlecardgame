using UnityEngine;

/// <summary>
/// Combo ring when reveal streak climbs — mid-play only.
/// </summary>
public static class RevealStreakRing
{
    public static void MaybePlay(Vector3 worldPos, int streak)
    {
        if (streak < 2) return;
        ComboRingVfx.Ensure()?.Pulse(worldPos, Mathf.Clamp(streak - 1, 1, 3));
    }
}
