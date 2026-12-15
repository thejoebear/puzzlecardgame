using UnityEngine;

/// <summary>
/// Escalating grit haptics for empty-stock dead-clicks — mid-play only.
/// </summary>
public static class EmptyStockGritHaptic
{
    public static void Play(int streak)
    {
        if (streak <= 0)
        {
            MobileHaptics.Error();
            return;
        }
        if (streak == 1)
        {
            MobileHaptics.Error();
            return;
        }
        // 2+: error + short encore so repeated empty taps feel heavier.
        MobileHaptics.Error();
        if (streak >= 2)
            MobileHaptics.RapidTap(Mathf.Min(streak + 1, 5));
    }
}
