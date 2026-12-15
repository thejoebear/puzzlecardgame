using UnityEngine;

/// <summary>
/// Soft combo-ring pulse on high empty-stock grit streaks — mid-play dead-click amp.
/// </summary>
public static class EmptyStockGritRing
{
    public static void MaybePlay(Vector3 worldPos, int streak)
    {
        if (streak < 2) return;
        ComboRingVfx.Ensure()?.Pulse(worldPos, Mathf.Clamp(streak - 1, 1, 3));
    }
}
