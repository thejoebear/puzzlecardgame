using UnityEngine;

/// <summary>
/// Soft dust ring around nebula engage — mid-play cosmic settle.
/// </summary>
public static class NebulaEngageDust
{
    public static void Play(Vector3 worldPos)
    {
        for (int i = 0; i < 6; i++)
        {
            float ang = (i / 6f) * Mathf.PI * 2f;
            CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + new Vector3(Mathf.Cos(ang) * 28f, Mathf.Sin(ang) * 22f, 0f));
        }
        CelestialVFXManager.Ensure()?.PlayRevealShimmer(worldPos);
    }
}
