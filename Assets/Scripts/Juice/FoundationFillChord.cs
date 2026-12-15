using UnityEngine;

/// <summary>
/// Soft chord when a foundation hits exact category size mid-clear — sensory only.
/// CategoryClear owns the big burst; this is the pre-clear fill snap.
/// </summary>
public static class FoundationFillChord
{
    private static float _nextAt;

    public static void MaybePlay(SolitaireManager manager, int foundationIndex, Vector3 worldPos)
    {
        if (manager == null) return;
        if (foundationIndex < 0 || foundationIndex >= manager.foundations.Length) return;
        var cat = manager.foundationCategories[foundationIndex];
        if (cat == null) return;
        if (!manager.activeCategorySizes.TryGetValue(cat.Value, out int target) || target <= 0) return;

        int count = manager.foundations[foundationIndex].Count;
        if (count != target - 1) return; // one-away fill telegraph
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.15f;

        // Visual telegraph only — CardLand / FoundationProgress own SFX.
        CelestialVFXManager.Ensure()?.PlayRevealShimmer(worldPos);
        ComboRingVfx.Ensure()?.Pulse(worldPos, 2);
    }
}
