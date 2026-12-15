using UnityEngine;

/// <summary>
/// Soft sensory settle on LoseStart — VFX/SFX only.
/// Does NOT touch celebration panel copy/CTAs (PR #9 ownership).
/// Clarity pass: LoseStart owns the lose beat; no extra whoosh.
/// </summary>
public static class LoseStartSettle
{
    public static void Play() { }
}
