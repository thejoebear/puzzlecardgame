using UnityEngine;

/// <summary>
/// Soft cue when double-tap auto-moves to tableau — mid-play only.
/// </summary>
public static class TableauAutoMoveCue
{
    public static void Play(Vector3 to)
    {
        // Visual only — AutoMoveTrail owns the auto-move SFX beat.
        CelestialVFXManager.Ensure()?.PlaySoftSpark(to);
    }
}
