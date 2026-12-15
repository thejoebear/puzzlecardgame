using UnityEngine;

/// <summary>
/// Soft tick the first time a drag enters a highlighted pile — mid-play lock-on feel.
/// </summary>
public static class ValidDropEnterTick
{
    private static Pile _lastPile;
    private static float _nextAt;

    public static void MaybePlay(Pile pile)
    {
        if (pile == null) return;
        if (pile == _lastPile) return;
        if (Time.unscaledTime < _nextAt) return;
        _lastPile = pile;
        _nextAt = Time.unscaledTime + 0.12f;
        // Visual only — DragNearTick owns the near-target SFX beat.
        CelestialVFXManager.Ensure()?.PlaySoftSpark(pile.transform.position);
    }

    public static void Clear()
    {
        _lastPile = null;
    }
}
