using UnityEngine;

/// <summary>
/// Soft encore bloom on category clear — mid-play clear beat (not celebration copy).
/// </summary>
public static class CategoryClearBloomEncore
{
    public static void Play(bool isFinalClear, int clearCombo)
    {
        if (CelestialJuiceManager.Instance == null) return;
        float intensity = (isFinalClear ? 1.4f : 1.2f) + clearCombo * 0.08f;
        CelestialJuiceManager.Instance.PulseBloom(intensity, 0.25f);
    }
}
