using UnityEngine;

/// <summary>
/// Evening retention nudge: if a streak is on the line and local hour is late,
/// toast once per day. Attached from MainMenuManager — no prefab wiring.
/// </summary>
public class DailyArchiveNudge : MonoBehaviour
{
    private const int NudgeHourLocal = 21; // 9pm local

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
        if (hour < NudgeHourLocal) return;

        string tipId = "daily_lastchance_" + DailyChallengeManager.TodayYmd();
        if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
        ProgressionManager.Instance.MarkTipSeen(tipId);

        string mode = "today's Archive";
        if (DailyChallengeManager.Instance != null)
        {
            var brief = DailyChallengeManager.Instance.GetTodayBrief();
            mode = brief.IsVoid
                ? DailyChallengeManager.DisplayNameForArchetypeId($"TheVoid.{brief.VoidFlavor}")
                : DailyChallengeManager.DisplayNameForArchetypeId(brief.Archetype.ToString());
        }

        PlayFeedbackToast.Ensure()?.Show(
            $"Last chance — streak {streak} needs {mode} before midnight.",
            4.0f);
    }
}
