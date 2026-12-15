using UnityEngine;

/// <summary>
/// Warm grit-colored soft sparks for empty-stock — mid-play only.
/// </summary>
public static class GritParticleColor
{
    public static readonly Color Grit = new Color(0.72f, 0.55f, 0.35f, 1f);

    public static void Burst(Vector3 worldPos)
    {
        // Runtime bursts use fixed colors; layer warm soft sparks as grit dust.
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        vfx.PlaySoftSpark(worldPos + Vector3.up * 8f);
        vfx.PlaySoftSpark(worldPos + Vector3.down * 10f + Vector3.left * 12f);
        vfx.PlaySoftSpark(worldPos + Vector3.down * 10f + Vector3.right * 12f);
        vfx.PlaySoftSpark(worldPos + Vector3.left * 22f);
        vfx.PlaySoftSpark(worldPos + Vector3.right * 22f);
    }
}
