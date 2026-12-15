using UnityEngine;

/// <summary>
/// Soft pulse across all non-empty foundations when cascade step is high —
/// board-wide mid-play amp, no celebration copy.
/// </summary>
public static class MultiFoundationPulse
{
    private static float _nextAt;

    public static void MaybePlay(SolitaireManager manager, int cascadeStep)
    {
        if (manager == null || cascadeStep < 4) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.4f;
        if (manager.foundationPiles == null) return;

        for (int i = 0; i < manager.foundationPiles.Length; i++)
        {
            var t = manager.foundationPiles[i];
            if (t == null || !t.gameObject.activeSelf) continue;
            if (manager.foundations == null || i >= manager.foundations.Length) continue;
            if (manager.foundations[i] == null || manager.foundations[i].Count == 0) continue;
            CelestialVFXManager.Ensure()?.PlaySoftSpark(t.position);
        }
    }
}
