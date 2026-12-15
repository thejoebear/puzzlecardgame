using UnityEngine;

/// <summary>
/// Soft haptic when an invalid move breaks an active cascade ladder.
/// </summary>
public static class CascadeBreakHaptic
{
    public static void MaybePlay(int cascadeStep)
    {
        if (cascadeStep < 2) return;
        MobileHaptics.RapidTap(Mathf.Min(cascadeStep, 4));
    }
}
