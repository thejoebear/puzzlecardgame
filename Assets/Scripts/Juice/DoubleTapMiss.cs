using UnityEngine;

/// <summary>
/// Soft visual accent on failed double-tap — InvalidMove owns the reject SFX.
/// </summary>
public static class DoubleTapMiss
{
    public static void Play(Vector3 worldPos)
    {
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
    }
}
