using UnityEngine;

/// <summary>
/// Shared Daily/Void retention copy helpers so menu, HUD, lose, restart, tip, and nudge stay in sync.
/// Owns clock + upcoming Void phrasing (tonight / tomorrow / in Nd).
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

    /// <summary>Restart suffix when streak still open: " · streak N · Nh left" or milder.</summary>
    public static string OpenStreakSuffix(int streak)
    {
        if (streak <= 0) return "";
        int hours = DailyChallengeManager.HoursUntilLocalMidnight();
        if (hours <= 6)
            return $" · streak {streak} · {DailyChallengeManager.StreakClockLabel()} left";
        return $" · streak {streak} still open";
    }

    /// <summary>Short clock fragment for mid-sentence pause copy: " · Nh left" or "".</summary>
    public static string ClockLeftFragment(int streak)
    {
        if (streak <= 0) return "";
        int hours = DailyChallengeManager.HoursUntilLocalMidnight();
        if (hours <= 6)
            return $" · {DailyChallengeManager.StreakClockLabel()} left";
        return "";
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
        int hours = DailyChallengeManager.HoursUntilLocalMidnight();
        string urgency = hours <= 1 ? "Minutes left" : "Last chance";
        if (DailyChallengeManager.DaysUntilNextVoid() == 0)
            return $"{urgency} — {DiesInClock(streak)}. Survive {mode} tonight.";
        if (!string.IsNullOrEmpty(voidTease))
            return $"{urgency} — {DiesInClock(streak)}. Clear {mode}; {voidTease}.";
        return $"{urgency} — {DiesInClock(streak)}. Clear {mode} before midnight.";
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
            if (!cleared)
            {
                string today = ModeLabelToday();
                if (!string.IsNullOrEmpty(today) && today.IndexOf("Void", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return $"{today} tonight";
                return "Void tonight";
            }
            // Post-clear on Void day — tease the next calendar Void (not "tonight").
            return NextVoidAfterTodayOrNull();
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

    /// <summary>Named Void after today (for post-clear practice / win calendar hooks).</summary>
    public static string NextVoidAfterTodayOrNull()
    {
        var t = System.DateTime.Today.AddDays(1);
        int tomorrowYmd = t.Year * 10000 + t.Month * 100 + t.Day;
        string eve = DailyChallengeManager.TomorrowVoidShortLabel();
        if (!string.IsNullOrEmpty(eve)) return $"{eve} tomorrow";
        int daysFromTomorrow = DailyChallengeManager.DaysUntilNextVoid(tomorrowYmd);
        // daysFromTomorrow==0 already handled; 1–2 → within 3 calendar days of today.
        if (daysFromTomorrow >= 1 && daysFromTomorrow <= 2)
        {
            string next = DailyChallengeManager.NextVoidShortLabel(tomorrowYmd);
            if (!string.IsNullOrEmpty(next)) return $"{next} in {daysFromTomorrow + 1}d";
        }
        return null;
    }
}
