using UnityEngine;

/// <summary>
/// Soft cue when auto-moving from waste to foundation — mid-play only.
/// </summary>
public static class WasteToFoundationCue
{
    public static void Play(Vector3 from, Vector3 to)
    {
        // Visual only — AutoMoveTrail owns the auto-move SFX beat.
        CelestialVFXManager.Ensure()?.EmitDragTrail(from);
        CelestialVFXManager.Ensure()?.PlaySoftSpark(to);
    }
}
