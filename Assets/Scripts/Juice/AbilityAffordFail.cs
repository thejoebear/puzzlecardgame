using UnityEngine;

/// <summary>
/// Soft differentiated fail when ability spend fails — mid-play, no celebration copy.
/// </summary>
public static class AbilityAffordFail
{
    public static void Play(Vector3 worldPos, AbilityEffect effect)
    {
        if (effect is AstralSightAbility)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayNearMiss();
            CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        }
        else if (effect is GravitationalPullAbility)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayDragCancelThud();
            CelestialVFXManager.Ensure()?.PlayErrorPuff(worldPos);
        }
        else if (effect is NebulaAbility)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayEmptyStockGrit();
            CelestialVFXManager.Ensure()?.PlayErrorPuff(worldPos);
        }
        else
        {
            FeelFeedback.Ensure()?.InvalidMove(worldPos);
            return;
        }
        MobileHaptics.Error();
    }
}
