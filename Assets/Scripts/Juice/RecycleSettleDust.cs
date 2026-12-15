using UnityEngine;

/// <summary>
/// Soft settle dust when stock recycles waste — mid-play only.
/// </summary>
public static class RecycleSettleDust
{
    public static void Play(Vector3 worldPos, int wasteCount)
    {
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        vfx.PlaySoftSpark(worldPos);
        vfx.PlaySoftSpark(worldPos + Vector3.down * 14f);
        if (wasteCount >= 6)
            vfx.PlayRevealShimmer(worldPos);
    }
}
