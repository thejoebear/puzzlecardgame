using UnityEngine;

/// <summary>
/// Soft dust ring on every foundation land — subtle mid-play settle.
/// </summary>
public static class FoundationLandDust
{
    private static float _nextAt;

    public static void Play(Vector3 worldPos)
    {
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.05f;
        for (int i = 0; i < 3; i++)
        {
            float ang = (i / 3f) * Mathf.PI * 2f + Time.unscaledTime;
            CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + new Vector3(Mathf.Cos(ang) * 14f, Mathf.Sin(ang) * 10f, 0f));
        }
    }
}
