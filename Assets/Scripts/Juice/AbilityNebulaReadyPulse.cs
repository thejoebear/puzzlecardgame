using UnityEngine;

/// <summary>
/// Soft nebula tick when Nebula becomes affordable — mid-play ready cue.
/// Distinct from Sight bright / Pull deep ready whooshes on AbilityButtonSpark.
/// </summary>
public static class AbilityNebulaReadyPulse
{
    public static void Play(Vector3 worldPos)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayNebulaTick(2);
        CelestialVFXManager.Ensure()?.PlayRevealShimmer(worldPos);
        ComboRingVfx.Ensure()?.Pulse(worldPos, 1);
    }
}
