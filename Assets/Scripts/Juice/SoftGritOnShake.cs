using UnityEngine;

/// <summary>
/// Soft visual accent under CardMotion.Shake — InvalidMove / EmptyStockGrit own SFX.
/// </summary>
public static class SoftGritOnShake
{
    public static void Play(Vector3 worldPos)
    {
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
    }
}
