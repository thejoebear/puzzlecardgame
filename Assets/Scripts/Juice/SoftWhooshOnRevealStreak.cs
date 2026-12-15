using UnityEngine;

/// <summary>
/// Soft whoosh when reveal streak hits 3+ — mid-play flip cascade feel.
/// </summary>
public static class SoftWhooshOnRevealStreak
{
    public static void MaybePlay(int streak)
    {
        // SoftWhooshCap owns mix clarity — only fire on strong streaks.
        if (streak < 5) return;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySoftWhooshBright();
    }
}
