using UnityEngine;

/// <summary>
/// Soft voice-cap so empty-stock grit layers don't pile into noise.
/// Primary grit always plays; extras (pitch/thud/whoosh) skip under cooldown.
/// </summary>
public static class EmptyStockGritCap
{
    private static float _nextExtraAt;

    public static bool AllowExtras()
    {
        if (Time.unscaledTime < _nextExtraAt) return false;
        _nextExtraAt = Time.unscaledTime + 0.18f;
        return true;
    }
}
