using UnityEngine;

/// <summary>
/// Soft grit when hint finds no move — mid-play dead-end telegraph.
/// Wired from SolitaireManager hint fallback path.
/// </summary>
public static class HintMissGrit
{
    private static float _nextAt;

    public static void Play(Vector3 worldPos)
    {
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.4f;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayNearMiss();
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        MobileHaptics.Light();
    }
}
