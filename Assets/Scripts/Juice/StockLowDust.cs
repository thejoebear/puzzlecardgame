using UnityEngine;

/// <summary>
/// Soft dust when stock runs low — mid-play telegraph, not celebration.
/// </summary>
public static class StockLowDust
{
    public static void Play(Vector3 worldPos, int remaining)
    {
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        vfx.PlaySoftSpark(worldPos);
        if (remaining <= 1)
            vfx.PlayErrorPuff(worldPos);
    }
}
