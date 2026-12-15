using UnityEngine;

/// <summary>
/// Soft micro-tick on every successful stock draw click — distinct from waste-land flick.
/// Wired from DrawStockCommand via FeelFeedback.WasteDraw already; this adds a stock-pile spark.
/// </summary>
public static class StockClickTick
{
    public static void Play(Vector3 stockPos, int remaining)
    {
        // Visual spark only — WasteDraw / EmptyStockGrit own the audio beats.
        CelestialVFXManager.Ensure()?.PlaySoftSpark(stockPos);
    }
}
