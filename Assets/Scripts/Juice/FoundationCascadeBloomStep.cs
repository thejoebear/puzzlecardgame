using UnityEngine;

/// <summary>
/// Soft bloom steps during foundation cascade — mid-play ladder amp
/// before CascadeFinaleBloom takes over at step 6+.
/// </summary>
public static class FoundationCascadeBloomStep
{
    private static float _nextAt;

    public static void MaybePlay(int step)
    {
        if (step < 3 || step >= 6) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.25f;
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.1f + step * 0.04f, 0.18f);
    }
}
