using UnityEngine;

/// <summary>
/// Shared Daily/Void retention copy helpers so menu, HUD, lose, restart, tip, and nudge stay in sync.
/// Owns clock + upcoming Void phrasing (Tight/Fog/Deep tomorrow or in Nd).
/// Toast/HUD/menu only — celebration panel owned elsewhere (#9).
/// </summary>
public static class DailyRetentionCopy
{
    public static string ModeLabelToday()
    {
        if (DailyChallengeManager.Instance == null) return "today's Archive";
        var brief = DailyChallengeManager.Instance.GetTodayBrief();
        return brief.IsVoid
            ? DailyChallengeManager.DisplayNameForArchetypeId($"TheVoid.{brief.VoidFlavor}")
            : DailyChallengeManager.DisplayNameForArchetypeId(brief.Archetype.ToString());
    }

    public static string DiesInClock(int streak)
    {
        return $"streak {streak} dies in {DailyChallengeManager.StreakClockLabel()}";
    }

    public static string AtRiskClock(int streak)
    {
        int hours = DailyChallengeManager.HoursUntilLocalMidnight();
        if (hours <= 6)
            return $"streak {streak} · {DailyChallengeManager.StreakClockLabel()}";
        return $"streak {streak}";
    }

    public static string VoidEveOrNull()
    {
        return DailyChallengeManager.DaysUntilNextVoid() == 1
            ? DailyChallengeManager.TomorrowVoidShortLabel()
            : null;
    }

    public static string LastChanceToast(int streak, string mode)
    {
        string voidTease = UpcomingVoidTease();
        if (DailyChallengeManager.DaysUntilNextVoid() == 0)
            return $"Last chance — {DiesInClock(streak)}. Survive {mode} tonight.";
        if (!string.IsNullOrEmpty(voidTease))
            return $"Last chance — {DiesInClock(streak)}. Clear {mode}; {voidTease}.";
        return $"Last chance — {DiesInClock(streak)}. Clear {mode} before midnight.";
    }

    /// <summary>Short "Tight Void tonight" / "Fog Void tomorrow" / "Deep Void in 2d" / null.
    /// Void-day tease only while today's clear is still open (post-clear skips "tonight").</summary>
    public static string UpcomingVoidTease()
    {
        int days = DailyChallengeManager.DaysUntilNextVoid();
        if (days == 0)
        {
            bool cleared = ProgressionManager.Instance != null
                && ProgressionManager.Instance.HasClearedDailyToday();
            if (cleared) return null;
            string today = ModeLabelToday();
            if (!string.IsNullOrEmpty(today) && today.IndexOf("Void", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return $"{today} tonight";
            return "Void tonight";
        }
        string eve = VoidEveOrNull();
        if (!string.IsNullOrEmpty(eve)) return $"{eve} tomorrow";
        if (days > 1 && days <= 3)
        {
            string next = DailyChallengeManager.NextVoidShortLabel();
            if (!string.IsNullOrEmpty(next)) return $"{next} in {days}d";
        }
        return null;
    }
}
