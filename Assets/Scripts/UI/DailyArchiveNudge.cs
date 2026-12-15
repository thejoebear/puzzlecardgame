using UnityEngine;

/// <summary>
/// Evening retention nudge: if a streak is on the line and local hour is late,
/// toast once per day. Attached from MainMenuManager — no prefab wiring.
/// </summary>
public class DailyArchiveNudge : MonoBehaviour
{
    private const int MiddayHourLocal = 12;    // noon — week+ streaks only
    private const int AfternoonHourLocal = 17; // 5pm — soft warn for long streaks
    private const int EveningHourLocal = 21;   // 9pm — last chance

    public static void Attach(MainMenuManager menu)
    {
        if (menu == null) return;
        DailyArchiveNudge nudge = menu.GetComponent<DailyArchiveNudge>();
        if (nudge == null) nudge = menu.gameObject.AddComponent<DailyArchiveNudge>();
        nudge.TryNudge();
    }

    public void TryNudge()
    {
        if (ProgressionManager.Instance == null) return;
        // Defer if menu just toasted a streak-break — avoid double-speak this frame.
        if (DailyMenuBinder.SuppressNudgeUntilUnscaled > Time.unscaledTime)
        {
            StartCoroutine(RetryAfterGate());
            return;
        }

        FireNudgeIfNeeded();
    }

    private System.Collections.IEnumerator RetryAfterGate()
    {
        while (Time.unscaledTime < DailyMenuBinder.SuppressNudgeUntilUnscaled)
            yield return null;
        yield return new WaitForSecondsRealtime(0.35f);
        FireNudgeIfNeeded();
    }

    private void FireNudgeIfNeeded()
    {
        if (ProgressionManager.Instance == null) return;
        ProgressionManager.Instance.ExpireBrokenDailyStreak();

        int streak = ProgressionManager.Instance.GetDailyStreak();
        if (streak < 3) return;
        if (ProgressionManager.Instance.HasClearedDailyToday()) return;

        int hour = System.DateTime.Now.Hour;
        string mode = ResolveModeLabel();
        int hoursLeft = DailyChallengeManager.HoursUntilLocalMidnight();
        string voidEve = DailyChallengeManager.DaysUntilNextVoid() == 1
            ? DailyChallengeManager.TomorrowVoidShortLabel()
            : null;

        // Evening last-chance (streak ≥ 3).
        if (hour >= EveningHourLocal)
        {
            string tipId = "daily_lastchance_" + DailyChallengeManager.TodayYmd();
            if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
            ProgressionManager.Instance.MarkTipSeen(tipId);

            string msg;
            string clock = DailyChallengeManager.StreakClockLabel();
            if (DailyChallengeManager.DaysUntilNextVoid() == 0)
                msg = $"Last chance — streak {streak} dies in {clock}. Survive {mode} tonight.";
            else if (!string.IsNullOrEmpty(voidEve))
                msg = $"Last chance — streak {streak} dies in {clock}. Clear {mode}; {voidEve} lands tomorrow.";
            else
                msg = $"Last chance — streak {streak} dies in {clock}. Clear {mode} before midnight.";
            PlayFeedbackToast.Ensure()?.Show(msg, 4.2f);
            MobileHaptics.Light();
            return;
        }

        // Afternoon soft warn for long streaks (≥ 5) — once per day.
        if (hour >= AfternoonHourLocal && streak >= 5)
        {
            string tipId = "daily_afternoon_" + DailyChallengeManager.TodayYmd();
            if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
            ProgressionManager.Instance.MarkTipSeen(tipId);

            string msg = !string.IsNullOrEmpty(voidEve)
                ? $"Streak {streak} still open — {voidEve} tomorrow. Clear {mode} tonight."
                : $"Streak {streak} still open — clear {mode} before midnight.";
            PlayFeedbackToast.Ensure()?.Show(msg, 3.6f);
            return;
        }

        // Midday ping for week+ streaks — keep the anxiety light.
        if (hour >= MiddayHourLocal && streak >= 7)
        {
            string tipId = "daily_midday_" + DailyChallengeManager.TodayYmd();
            if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
            ProgressionManager.Instance.MarkTipSeen(tipId);

            string msg = !string.IsNullOrEmpty(voidEve)
                ? $"Week streak {streak} — clear {mode} today. {voidEve} tomorrow."
                : $"Week streak {streak} — clear {mode} before midnight.";
            PlayFeedbackToast.Ensure()?.Show(msg, 3.2f);
        }
    }

    private static string ResolveModeLabel()
    {
        if (DailyChallengeManager.Instance == null) return "today's Archive";
        var brief = DailyChallengeManager.Instance.GetTodayBrief();
        return brief.IsVoid
            ? DailyChallengeManager.DisplayNameForArchetypeId($"TheVoid.{brief.VoidFlavor}")
            : DailyChallengeManager.DisplayNameForArchetypeId(brief.Archetype.ToString());
    }
}
