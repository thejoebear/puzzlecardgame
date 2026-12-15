using UnityEngine;

/// <summary>
/// Soft settle dust when a drag cancel thuds home — mid-play only.
/// </summary>
public static class DragCancelSettleDust
{
    public static void Play(Vector3 worldPos, int stackSize)
    {
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        vfx.PlaySoftSpark(worldPos + Vector3.down * 12f);
        if (stackSize >= 2)
            vfx.PlaySoftSpark(worldPos + Vector3.left * 14f);
        if (stackSize >= 4)
            vfx.PlaySoftSpark(worldPos + Vector3.right * 14f);
    }
}
