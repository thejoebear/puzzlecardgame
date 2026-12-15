using UnityEngine;

/// <summary>
/// Soft dust + shimmer when a foundation unlocks mid-play.
/// </summary>
public static class FoundationUnlockDust
{
    public static void Play(Vector3 worldPos)
    {
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        vfx.PlaySoftSpark(worldPos + Vector3.up * 16f);
        vfx.PlaySoftSpark(worldPos + Vector3.left * 20f);
        vfx.PlaySoftSpark(worldPos + Vector3.right * 20f);
        vfx.PlayStarIgnite(worldPos);
    }
}
