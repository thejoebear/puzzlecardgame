using UnityEngine;

/// <summary>
/// Soft screen shake amp for Pull casts that move many cards — mid-play only.
/// </summary>
public static class AbilityPullShake
{
    public static void MaybePlay(int cascadeCount)
    {
        if (cascadeCount < 4) return;
        if (ScreenShake.Instance != null)
            ScreenShake.Instance.Shake(0.14f, 0.12f + cascadeCount * 0.01f);
        MobileHaptics.RapidTap(Mathf.Min(cascadeCount, 5));
    }
}
