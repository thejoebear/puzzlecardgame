using UnityEngine;

/// <summary>
/// Light haptic pulses on cascade tick steps — mid-play only.
/// </summary>
public static class CascadeTickHaptic
{
    public static void MaybePlay(int step)
    {
        if (step < 2) return;
        if (step % 2 == 0) MobileHaptics.Light();
        else if (step >= 5) MobileHaptics.RapidTap(step);
    }
}
