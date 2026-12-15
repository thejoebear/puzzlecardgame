using UnityEngine;

/// <summary>
/// Soft pre-burst shimmer one beat before CategoryClear juice lands —
/// called when foundation is about to complete (fill == target).
/// Mid-play only; CategoryClear still owns the big beat.
/// </summary>
public static class ClearPreBurst
{
    private static float _nextAt;

    public static void MaybePlay(SolitaireManager manager, int foundationIndex, Vector3 worldPos)
    {
        if (manager == null) return;
        if (foundationIndex < 0 || foundationIndex >= manager.foundations.Length) return;
        var cat = manager.foundationCategories[foundationIndex];
        if (cat == null) return;
        if (!manager.activeCategorySizes.TryGetValue(cat.Value, out int target) || target <= 0) return;
        if (manager.foundations[foundationIndex].Count != target) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.25f;

        // Visual pre-flash only — CategoryClear owns the clear SFX/haptic beat.
        CelestialVFXManager.Ensure()?.PlayRevealShimmer(worldPos);
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.2f, 0.22f);
    }
}
