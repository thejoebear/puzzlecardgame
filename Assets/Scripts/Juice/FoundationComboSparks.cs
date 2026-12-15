using UnityEngine;

/// <summary>
/// Extra soft sparks orbiting the land point at high foundation combo — mid-play only.
/// </summary>
public static class FoundationComboSparks
{
    public static void Play(Vector3 worldPos, int step)
    {
        if (step < 2) return;
        FoundationComboWhoosh.MaybePlay(step);
        int n = Mathf.Min(step + 1, 5);
        for (int i = 0; i < n; i++)
        {
            float ang = (i / (float)n) * Mathf.PI * 2f;
            float r = 16f + step * 3f;
            CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, 0f));
        }
    }
}
