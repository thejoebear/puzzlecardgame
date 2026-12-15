using UnityEngine;

/// <summary>
/// Anomaly + rapid-tap encore for Nebula engage — distinct from Sight soft / Pull medium.
/// </summary>
public static class NebulaCastHaptic
{
    public static void Play()
    {
        MobileHaptics.Anomaly();
        MobileHaptics.RapidTap(4);
    }
}
