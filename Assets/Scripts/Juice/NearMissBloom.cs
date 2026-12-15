using UnityEngine;

/// <summary>
/// Soft bloom on near-miss reject — mid-play almost-valid flavor.
/// </summary>
public static class NearMissBloom
{
    public static void Play()
    {
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.12f, 0.2f);
    }
}
