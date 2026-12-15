using UnityEngine;

/// <summary>
/// Soft spark every Nth dealt card for deal rhythm — mid-play board wake.
/// Called from FeelFeedback.CardDeal.
/// </summary>
public static class DealCardStagger
{
    public static void OnDeal(int dealIndex, Vector3 worldPos)
    {
        if (dealIndex <= 0) return;
        if (dealIndex % 3 != 0) return;
        // Visual rhythm only — CardDeal flick + DealStaggerWhoosh own SFX.
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
    }
}
