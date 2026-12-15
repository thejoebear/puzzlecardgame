using UnityEngine;

/// <summary>
/// Soft tick when landing a still-mystery card — mid-play telegraph.
/// </summary>
public static class MysteryLandTick
{
    public static void MaybePlay(CardDisplay display, Vector3 worldPos)
    {
        if (display == null || !display.IsMystery) return;
        // Visual telegraph only — CardLand owns the land SFX beat.
        CelestialVFXManager.Ensure()?.PlayRevealShimmer(worldPos);
    }
}
