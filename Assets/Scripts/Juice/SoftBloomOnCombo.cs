using UnityEngine;

/// <summary>
/// Extra soft bloom pulse when foundation combo hits step 3+ — mid-play amp.
/// </summary>
public static class SoftBloomOnCombo
{
    private static float _nextAt;

    public static void MaybePlay(int comboStep)
    {
        if (comboStep < 3) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.35f;
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.25f + comboStep * 0.08f, 0.25f);
    }
}
