using UnityEngine;

/// <summary>
/// Deep inward dust for Pull cast — differentiates from Sight fan / Nebula ignite.
/// </summary>
public static class AbilityPullDust
{
    public static void Play(Vector3 worldPos)
    {
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        vfx.PlaySoftSpark(worldPos);
        vfx.PlaySoftSpark(worldPos + Vector3.down * 18f);
        vfx.PlayErrorPuff(worldPos); // soft inward grit, not error meaning
        vfx.EmitDragTrail(worldPos + Vector3.left * 40f);
        vfx.EmitDragTrail(worldPos + Vector3.right * 40f);
    }
}
