using UnityEngine;

/// <summary>
/// Soft screen shake on empty-stock grit — complements GritShakeAmp pile shake.
/// </summary>
public static class EmptyStockGritShake
{
    public static void MaybePlay(int streak)
    {
        if (streak < 1) return;
        if (ScreenShake.Instance == null) return;
        // FeelFeedback already shakes; this adds a tiny encore on high streak.
        if (streak < 4) return;
        ScreenShake.Instance.Shake(0.08f + streak * 0.01f, 0.08f);
    }
}
