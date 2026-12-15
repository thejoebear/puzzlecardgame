using UnityEngine;

/// <summary>
/// Slightly stronger shake on empty-stock grit streak ≥3 — mid-play only.
/// </summary>
public static class GritShakeAmp
{
    public static void MaybeShake(Transform stockPile, int streak)
    {
        if (stockPile == null || streak < 3) return;
        var motion = stockPile.GetComponent<CardMotion>();
        if (motion == null) motion = stockPile.gameObject.AddComponent<CardMotion>();
        motion.Shake();
    }
}
