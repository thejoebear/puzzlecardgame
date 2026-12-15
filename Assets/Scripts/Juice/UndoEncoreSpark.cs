using UnityEngine;

/// <summary>
/// Extra soft spark trail on rapid undo streaks — mid-play rewind feel.
/// </summary>
public static class UndoEncoreSpark
{
    public static void Play(Vector3 worldPos, int undoStreak)
    {
        if (undoStreak < 2) return;
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        for (int i = 0; i < Mathf.Min(undoStreak, 4); i++)
            vfx.PlaySoftSpark(worldPos + Vector3.left * (14f * i) + Vector3.up * (6f * (i % 2)));
    }
}
