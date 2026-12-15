using UnityEngine;

/// <summary>
/// Soft spark accents during deal stagger whooshes — mid-play board wake.
/// </summary>
public static class DealStaggerSpark
{
    public static void MaybePlay(int index, Vector3 worldPos)
    {
        if ((index % 3) != 0) return;
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
    }
}
