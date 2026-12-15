using UnityEngine;

/// <summary>
/// Soft bloom dip on high empty-stock grit — mid-play dead-click weight.
/// </summary>
public static class EmptyStockGritBloom
{
    public static void MaybePlay(int streak)
    {
        if (streak < 3) return;
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.05f + streak * 0.04f, 0.2f);
    }
}
