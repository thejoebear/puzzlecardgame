using UnityEngine;

/// <summary>
/// Soft encore bloom for Sight cast — distinct from Pull/Nebula cast blooms.
/// </summary>
public static class AbilitySightBloomEncore
{
    public static void Play()
    {
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.15f, 0.22f);
    }
}
