using UnityEngine;

/// <summary>
/// Extra haptic encore at foundation combo step 4+ — mid-play only.
/// </summary>
public static class ComboStepHapticEncore
{
    public static void MaybePlay(int step)
    {
        if (step < 4) return;
        MobileHaptics.ComboStep(step);
    }
}
