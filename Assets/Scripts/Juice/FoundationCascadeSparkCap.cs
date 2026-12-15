using UnityEngine;

/// <summary>
/// Caps cascade soft-spark density so long Pull chains don't particle-flood.
/// Steps 1–3: one spark; 4+: spark + trail only every other step.
/// </summary>
public static class FoundationCascadeSparkCap
{
    public static void Play(Vector3 worldPos, int step)
    {
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        Vector3 pos = CascadeSparkHeight.Offset(worldPos, step);
        vfx.PlaySoftSpark(pos);
        if (step >= 4 && (step % 2) == 0)
            vfx.EmitDragTrail(pos);
    }
}
