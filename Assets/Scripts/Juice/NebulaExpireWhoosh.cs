using UnityEngine;

/// <summary>
/// Cosmic exhale when Nebula expires — distinct from Sight/Pull cast whooshes.
/// </summary>
public static class NebulaExpireWhoosh
{
    public static void Play(Vector3 worldPos)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayNebulaTick(0);
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        ComboRingVfx.Ensure()?.Pulse(worldPos, 1);
    }
}
