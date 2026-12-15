using UnityEngine;

/// <summary>
/// Soft cascade tick when double-tap auto-moves to foundation — mid-play only.
/// </summary>
public static class AutoMoveFoundationCue
{
    public static void Play(Vector3 to)
    {
        // Visual only — AutoMoveTrail owns the auto-move SFX beat.
        CelestialVFXManager.Ensure()?.PlaySoftSpark(to);
    }
}
