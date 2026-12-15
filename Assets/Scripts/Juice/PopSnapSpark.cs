using UnityEngine;

/// <summary>
/// Extra soft spark on PopSnap land settle — mid-play only.
/// Called from CardMotion when FeelFeedback is present.
/// </summary>
public static class PopSnapSpark
{
    private static float _nextAt;

    public static void MaybePlay(Vector3 worldPos)
    {
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.08f;
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + Vector3.down * 6f);
    }
}
