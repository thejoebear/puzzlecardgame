using UnityEngine;

/// <summary>
/// Soft grit tick when an invalid move breaks an active cascade ladder.
/// </summary>
public static class CascadeStepReset
{
    public static void MaybePlay(int cascadeStep, Vector3 worldPos)
    {
        if (cascadeStep < 2) return;
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
    }
}
