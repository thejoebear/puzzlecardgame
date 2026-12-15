using UnityEngine;

/// <summary>
/// Soft bloom encore on foundation unlock — mid-play presence.
/// </summary>
public static class FoundationUnlockBloom
{
    public static void Play()
    {
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.2f, 0.22f);
    }
}
