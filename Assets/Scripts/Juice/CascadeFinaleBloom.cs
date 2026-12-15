using UnityEngine;

/// <summary>
/// Soft finale bloom when cascade step hits 6+ — mid-play amp only.
/// </summary>
public static class CascadeFinaleBloom
{
    private static float _nextAt;

    public static void MaybePlay(int step)
    {
        if (step < 6) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.5f;
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.6f, 0.4f);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayDealFlourish();
        // Ring owned by caller via FoundationCascadeFinaleRing when worldPos available.
    }

    public static void MaybePlay(int step, Vector3 worldPos)
    {
        MaybePlay(step);
        FoundationCascadeFinaleRing.MaybePlay(worldPos, step);
    }
}
