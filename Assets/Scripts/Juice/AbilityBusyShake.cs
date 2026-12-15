using UnityEngine;

/// <summary>
/// Soft differentiated busy feedback when re-pressing an active ability —
/// Nebula already ticks; this covers generic busy button shake spark.
/// </summary>
public static class AbilityBusyShake
{
    public static void Play(Vector3 worldPos, AbilityEffect effect)
    {
        if (effect is NebulaAbility) return; // NebulaMoveTick / busy path owns it
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayNearMiss();
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        MobileHaptics.Light();
    }
}
