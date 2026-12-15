using UnityEngine;

/// <summary>
/// Soft sting when a face-up anomaly card is first revealed mid-play.
/// Hooks CardReveal path via FeelFeedback — no celebration copy.
/// </summary>
public static class AnomalyRevealTick
{
    private static float _nextAt;

    public static void MaybePlay(CardDisplay display)
    {
        if (display == null || display.cardData == null) return;
        if (display.cardData.anomaly == AnomalyType.None) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.2f;

        Vector3 pos = display.transform.position;
        // Visual telegraph only — CardReveal owns the reveal SFX beat.
        CelestialVFXManager.Ensure()?.PlayFocusEffect(pos);
    }
}
