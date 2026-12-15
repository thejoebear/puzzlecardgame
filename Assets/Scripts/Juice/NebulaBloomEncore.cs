using UnityEngine;

/// <summary>
/// Heavy encore bloom for Nebula engage — distinct from Sight soft / Pull medium.
/// </summary>
public static class NebulaBloomEncore
{
    public static void Play()
    {
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.65f, 0.35f);
    }
}
