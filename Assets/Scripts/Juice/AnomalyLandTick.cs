using UnityEngine;

/// <summary>
/// Soft focus tick when landing an anomaly card — mid-play telegraph before trigger.
/// </summary>
public static class AnomalyLandTick
{
    public static void MaybePlay(CardDisplay display, Vector3 worldPos)
    {
        if (display == null || display.cardData == null) return;
        if (display.cardData.anomaly == AnomalyType.None) return;
        // Visual telegraph only — CardLand owns the land SFX beat.
        CelestialVFXManager.Ensure()?.PlayFocusEffect(worldPos);
        ComboRingVfx.Ensure()?.Pulse(worldPos, 1);
    }
}
