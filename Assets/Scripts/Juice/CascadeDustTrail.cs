using UnityEngine;

/// <summary>
/// Soft dust along cascade spark path — mid-play foundation ladder amp.
/// </summary>
public static class CascadeDustTrail
{
    public static void MaybePlay(Vector3 worldPos, int step)
    {
        if (step < 2) return;
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        vfx.PlaySoftSpark(worldPos + Vector3.left * (8f * step));
        vfx.PlaySoftSpark(worldPos + Vector3.right * (8f * step));
        if (step >= 5)
            vfx.EmitDragTrail(worldPos + Vector3.up * 20f);
    }
}
