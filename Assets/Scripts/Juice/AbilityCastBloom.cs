using UnityEngine;

/// <summary>
/// Differentiated bloom colors conceptually via intensity — Sight soft, Pull medium, Nebula heavy.
/// Mid-play post only.
/// </summary>
public static class AbilityCastBloom
{
    public static void Sight()
    {
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.2f, 0.28f);
    }

    public static void Pull()
    {
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.55f, 0.35f);
    }

    public static void Nebula()
    {
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.9f, 0.5f);
    }
}
