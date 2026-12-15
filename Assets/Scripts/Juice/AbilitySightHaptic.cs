using UnityEngine;

/// <summary>
/// SoftSuccess + light encore for Sight cast — distinct from Pull medium / Nebula anomaly.
/// </summary>
public static class AbilitySightHaptic
{
    public static void Play()
    {
        MobileHaptics.SoftSuccess();
        MobileHaptics.Light();
    }
}
