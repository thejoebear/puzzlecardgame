using UnityEngine;

/// <summary>
/// Soft haptic voice-cap for cascade ticks — RapidTap only every other high step.
/// Keeps Pull chains from buzzing constantly.
/// </summary>
public static class FoundationCascadeHapticCap
{
    public static void MaybePlay(int step)
    {
        if (step < 3) return;
        if ((step % 2) != 0) return;
        MobileHaptics.RapidTap(Mathf.Min(step, 5));
    }
}
