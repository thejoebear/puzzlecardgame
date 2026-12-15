using UnityEngine;

/// <summary>
/// Soft gate so ability cast whoosh tails don't stack with refund/fail in the same beat.
/// Mid-play only.
/// </summary>
public static class AbilityCastSfxCap
{
    private static float _nextCastAt;

    public static bool AllowCast()
    {
        if (Time.unscaledTime < _nextCastAt) return false;
        _nextCastAt = Time.unscaledTime + 0.2f;
        return true;
    }
}
