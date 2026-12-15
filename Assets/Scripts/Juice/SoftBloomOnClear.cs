using UnityEngine;

/// <summary>
/// Soft encore bloom when clear streak hits 2+ — mid-play only.
/// Rate-limited so CategoryClear's primary bloom stays the lead voice.
/// </summary>
public static class SoftBloomOnClear
{
    private static float _nextAt;

    public static void MaybePlay(int clearStep)
    {
        if (clearStep < 2) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.4f;
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.15f + clearStep * 0.08f, 0.22f);
    }
}
