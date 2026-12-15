using UnityEngine;

/// <summary>
/// Medium + rapid-tap encore for Pull cast — distinct from Sight soft / Nebula anomaly.
/// </summary>
public static class AbilityPullHaptic
{
    public static void Play()
    {
        MobileHaptics.Medium();
        MobileHaptics.RapidTap(3);
    }
}
