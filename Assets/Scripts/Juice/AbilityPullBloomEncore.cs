using UnityEngine;

/// <summary>
/// Medium encore bloom for Pull cast — distinct from Sight soft / Nebula heavy.
/// </summary>
public static class AbilityPullBloomEncore
{
    public static void Play()
    {
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.35f, 0.28f);
    }
}
