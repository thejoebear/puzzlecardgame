using UnityEngine;

/// <summary>
/// Extra soft ring when a card lands on an empty tableau column — mid-play invite settle.
/// Called from TableauCapacityNudge path or CardLand hooks via FeelFeedback.
/// </summary>
public static class TableauEmptyLand
{
    public static void AfterLand(SolitaireManager manager, int tableauIndex, Vector3 worldPos)
    {
        if (manager == null) return;
        if (tableauIndex < 0 || tableauIndex >= manager.tableaus.Length) return;
        if (manager.tableaus[tableauIndex].Count != 1) return; // just became the sole card

        // Visual only — CardLand owns the land SFX beat.
        CelestialVFXManager.Ensure()?.PlayRevealShimmer(worldPos);
        ComboRingVfx.Ensure()?.Pulse(worldPos, 1);
    }
}
