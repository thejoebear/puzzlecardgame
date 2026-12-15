using UnityEngine;

/// <summary>
/// Empty-stock grit haptic ladder — wraps MobileHaptics without expanding its API surface.
/// </summary>
public static class MobileHapticsEmptyStock
{
    public static void Play(int streak)
    {
        EmptyStockGritHaptic.Play(streak);
    }
}
