using UnityEngine;

/// <summary>
/// Soft bloom on locked-pile reject — mid-play grit flavor.
/// </summary>
public static class LockedPileRejectBloom
{
    public static void Play()
    {
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.1f, 0.2f);
    }
}
