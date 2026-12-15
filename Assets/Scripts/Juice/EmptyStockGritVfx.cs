using UnityEngine;

/// <summary>
/// Extra grit particles when EmptyStockGrit fires — sand-like soft puffs.
/// Hooks via FeelFeedback call; also usable standalone.
/// </summary>
public static class EmptyStockGritVfx
{
    public static void Burst(Vector3 worldPos)
    {
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        vfx.PlayErrorPuff(worldPos);
        vfx.PlaySoftSpark(worldPos + Vector3.left * 18f);
        vfx.PlaySoftSpark(worldPos + Vector3.right * 18f);
        vfx.PlaySoftSpark(worldPos + Vector3.down * 14f);
        GritParticleColor.Burst(worldPos);
    }
}
