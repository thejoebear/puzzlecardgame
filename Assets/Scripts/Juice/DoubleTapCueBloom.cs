using UnityEngine;

/// <summary>
/// Soft bloom on double-tap cue — mid-play lock-on.
/// </summary>
public static class DoubleTapCueBloom
{
    public static void Play()
    {
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.1f, 0.18f);
    }
}
