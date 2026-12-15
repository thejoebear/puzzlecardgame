using UnityEngine;

/// <summary>
/// Soft sensory settle on WinStart — VFX/SFX only.
/// Does NOT touch celebration panel copy/CTAs (PR #9 ownership).
/// Clarity pass: WinStart owns the win beat; no extra whoosh.
/// </summary>
public static class WinStartSettle
{
    public static void Play() { }
}
