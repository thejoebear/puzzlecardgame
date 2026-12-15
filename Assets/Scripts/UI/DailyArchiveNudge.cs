using UnityEngine;

/// <summary>
/// Retention nudge ladder (local clock, once each tip/day): midday week+ → afternoon ≥5 →
/// dusk 19:00 ≥3 → evening 21:00 last-chance. Names upcoming Void via DailyRetentionCopy.
/// Attached from MainMenuManager — no prefab wiring.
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
        if (streak < 2) return;
        if (ProgressionManager.Instance.HasClearedDailyToday()) return;

        int hour = System.DateTime.Now.Hour;
        string mode = DailyRetentionCopy.ModeLabelToday();
        string voidTease = DailyRetentionCopy.UpcomingVoidTease();
        bool voidPressure = DailyChallengeManager.DaysUntilNextVoid() <= 1;

        // Evening last-chance (streak ≥ 3, or ≥ 2 on Void eve / Void day).
        if (hour >= EveningHourLocal && (streak >= 3 || (streak >= 2 && voidPressure)))
        {
            string tipId = "daily_lastchance_" + DailyChallengeManager.TodayYmd();
            if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
            ProgressionManager.Instance.MarkTipSeen(tipId);

            PlayFeedbackToast.Ensure()?.Show(DailyRetentionCopy.LastChanceToast(streak, mode), 4.2f);
            MobileHaptics.Light();
            return;
        }

        // Dusk warn (streak ≥ 3, or ≥ 2 on Void eve / Void day).
        if (hour >= DuskHourLocal && (streak >= 3 || (streak >= 2 && voidPressure)))
        {
            string tipId = "daily_dusk_" + DailyChallengeManager.TodayYmd();
            if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
            ProgressionManager.Instance.MarkTipSeen(tipId);

            string msg;
            if (DailyChallengeManager.DaysUntilNextVoid() == 0)
                msg = $"Dusk — {DailyRetentionCopy.DiesInClock(streak)}. Survive {mode} tonight.";
            else if (!string.IsNullOrEmpty(voidTease))
                msg = $"Dusk — {DailyRetentionCopy.DiesInClock(streak)}. {voidTease} after {mode}.";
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
            if (DailyChallengeManager.DaysUntilNextVoid() == 0)
                msg = $"Streak {streak} still open — survive {mode} before midnight.";
            else if (!string.IsNullOrEmpty(voidTease))
                msg = $"Streak {streak} still open — {voidTease}. Clear {mode} tonight.";
            else
                msg = $"Streak {streak} still open — clear {mode} before midnight.";
            PlayFeedbackToast.Ensure()?.Show(msg, 3.6f);
            if (DailyChallengeManager.DaysUntilNextVoid() <= 1)
                MobileHaptics.Light();
            return;
        }

        // Midday ping for week+ streaks — keep the anxiety light.
        if (hour >= MiddayHourLocal && streak >= 7)
        {
            string tipId = "daily_midday_" + DailyChallengeManager.TodayYmd();
            if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
            ProgressionManager.Instance.MarkTipSeen(tipId);

            string msg;
            if (DailyChallengeManager.DaysUntilNextVoid() == 0)
                msg = $"Week streak {streak} — survive {mode} today.";
            else if (!string.IsNullOrEmpty(voidTease))
                msg = $"Week streak {streak} — clear {mode} today. {voidTease}.";
            else
                msg = $"Week streak {streak} — clear {mode} before midnight.";
            PlayFeedbackToast.Ensure()?.Show(msg, 3.2f);
        }
    }
}
