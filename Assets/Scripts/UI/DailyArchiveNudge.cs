using UnityEngine;

/// <summary>
/// Evening retention nudge: if a streak is on the line and local hour is late,
/// toast once per day. Attached from MainMenuManager — no prefab wiring.
/// </summary>
public class DailyArchiveNudge : MonoBehaviour
{
    private const int MiddayHourLocal = 12;    // noon — week+ streaks only
    private const int AfternoonHourLocal = 17; // 5pm — soft warn for long streaks
    private const int DuskHourLocal = 19;      // 7pm — rising anxiety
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
        string mode = DailyRetentionCopy.ModeLabelToday();
        string voidEve = DailyRetentionCopy.VoidEveOrNull();

        // Evening last-chance (streak ≥ 3).
        if (hour >= EveningHourLocal)
        {
            string tipId = "daily_lastchance_" + DailyChallengeManager.TodayYmd();
            if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
            ProgressionManager.Instance.MarkTipSeen(tipId);

            PlayFeedbackToast.Ensure()?.Show(DailyRetentionCopy.LastChanceToast(streak, mode), 4.2f);
            MobileHaptics.Light();
            return;
        }

        // Dusk warn (streak ≥ 3) — clock gets louder before last-chance.
        if (hour >= DuskHourLocal && streak >= 3)
        {
            string tipId = "daily_dusk_" + DailyChallengeManager.TodayYmd();
            if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
            ProgressionManager.Instance.MarkTipSeen(tipId);

            string msg;
            if (DailyChallengeManager.DaysUntilNextVoid() == 0)
                msg = $"Dusk — {DailyRetentionCopy.DiesInClock(streak)}. Survive {mode} tonight.";
            else if (!string.IsNullOrEmpty(voidEve))
                msg = $"Dusk — {DailyRetentionCopy.DiesInClock(streak)}. {voidEve} tomorrow after {mode}.";
            else
                msg = $"Dusk — {DailyRetentionCopy.DiesInClock(streak)}. Clear {mode} tonight.";
            PlayFeedbackToast.Ensure()?.Show(msg, 3.8f);
            MobileHaptics.Light();
            return;
        }

        // Afternoon soft warn for long streaks (≥ 5) — once per day.
        if (hour >= AfternoonHourLocal && streak >= 5)
        {
            string tipId = "daily_afternoon_" + DailyChallengeManager.TodayYmd();
            if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
            ProgressionManager.Instance.MarkTipSeen(tipId);

            string msg;
            if (!string.IsNullOrEmpty(voidEve))
                msg = $"Streak {streak} still open — {voidEve} tomorrow. Clear {mode} tonight.";
            else
            {
                int days = DailyChallengeManager.DaysUntilNextVoid();
                string next = days > 1 && days <= 3 ? DailyChallengeManager.NextVoidShortLabel() : null;
                msg = !string.IsNullOrEmpty(next)
                    ? $"Streak {streak} still open — {next} in {days}d. Clear {mode} tonight."
                    : $"Streak {streak} still open — clear {mode} before midnight.";
            }
            PlayFeedbackToast.Ensure()?.Show(msg, 3.6f);
            return;
        }

        // Midday ping for week+ streaks — keep the anxiety light.
        if (hour >= MiddayHourLocal && streak >= 7)
        {
            string tipId = "daily_midday_" + DailyChallengeManager.TodayYmd();
            if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
            ProgressionManager.Instance.MarkTipSeen(tipId);

            string msg;
            if (!string.IsNullOrEmpty(voidEve))
                msg = $"Week streak {streak} — clear {mode} today. {voidEve} tomorrow.";
            else
            {
                int days = DailyChallengeManager.DaysUntilNextVoid();
                string next = days > 1 && days <= 3 ? DailyChallengeManager.NextVoidShortLabel() : null;
                msg = !string.IsNullOrEmpty(next)
                    ? $"Week streak {streak} — clear {mode} today. {next} in {days}d."
                    : $"Week streak {streak} — clear {mode} before midnight.";
            }
            PlayFeedbackToast.Ensure()?.Show(msg, 3.2f);
        }
    }
}
