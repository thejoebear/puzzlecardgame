using UnityEngine;

/// <summary>
/// Bright spark fan around Sight cast origin — differentiates from Pull/Nebula VFX.
/// </summary>
public static class AbilitySightSparkFan
{
    public static void Play(Vector3 worldPos)
    {
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        vfx.PlaySoftSpark(worldPos + Vector3.up * 22f);
        vfx.PlaySoftSpark(worldPos + Vector3.left * 28f);
        vfx.PlaySoftSpark(worldPos + Vector3.right * 28f);
        vfx.PlayRevealShimmer(worldPos);
    }
}
