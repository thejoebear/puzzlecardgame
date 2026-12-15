using UnityEngine;

/// <summary>
/// Alternating cascade tick flavor — odd steps bright whoosh, even steps deep.
/// Rate-limited so Pull chains don't whoosh-flood (CascadePitchLadder owns 3/5/7).
/// </summary>
public static class CascadeTickVoice
{
    private static float _nextAt;

    public static void MaybePlay(int step)
    {
        // FoundationCascadeSfxCap owns the cascade beat (clarity pass).
    }
}
