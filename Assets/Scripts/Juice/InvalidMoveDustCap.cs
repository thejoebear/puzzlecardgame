using UnityEngine;

/// <summary>
/// Soft error puff density cap — first invalid gets puff, rapid invalids get grit only.
/// </summary>
public static class InvalidMoveDustCap
{
    private static float _nextFullAt;

    public static void Play(Vector3 worldPos, bool brokeCombo)
    {
        // Combo-break trail is owned by FeelFeedback.InvalidMove — skip dust here.
        if (brokeCombo) return;
        if (Time.unscaledTime < _nextFullAt)
        {
            CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
            return;
        }
        _nextFullAt = Time.unscaledTime + 0.35f;
        CelestialVFXManager.Ensure()?.PlayErrorPuff(worldPos);
    }
}
