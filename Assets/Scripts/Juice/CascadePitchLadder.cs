using UnityEngine;

/// <summary>
/// Ensures cascade ticks also nudge foundation-land pitch feel via a soft whoosh layer.
/// Called from FoundationCascadeTick at high steps.
/// </summary>
public static class CascadePitchLadder
{
    public static void MaybePlay(int step)
    {
        // FoundationCascadeSfxCap owns the cascade beat (clarity pass).
    }
}
