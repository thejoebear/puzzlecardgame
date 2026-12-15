using UnityEngine;

/// <summary>
/// One-shot tips for puzzle modifiers. Persisted via ProgressionManager tip ids.
/// </summary>
public class OnboardingTipSystem : MonoBehaviour
{
    public static OnboardingTipSystem Instance { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    public static OnboardingTipSystem Ensure()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("OnboardingTipSystem");
        Instance = go.AddComponent<OnboardingTipSystem>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    public void TryShow(string tipId, string message)
    {
        if (string.IsNullOrEmpty(tipId) || string.IsNullOrEmpty(message)) return;
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.HasSeenTip(tipId)) return;

        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.MarkTipSeen(tipId);

        PlayFeedbackToast toast = PlayFeedbackToast.Ensure();
        if (toast != null)
            toast.Show(message, 3.6f);
        else
            ShipLog.Info($"<color=cyan>[Tip]</color> {message}");
    }

    public void NotifyLevelStarted(LevelData level)
    {
        if (level == null) return;

        // Daily brief is toasted from MainMenuManager on start; keep tips for modifiers only.

        if (level.useMysteryCards)
            TryShow("tip_mystery", "Mystery cards hide their topic until revealed — try Astral Sight if you get stuck.");
        if (level.lockedFoundationSlots > 0)
            TryShow("tip_locks", "Some foundations are locked. Clear a full category to unlock the next slot.");
        bool voidBoard = level.isTheVoid || level.foundationSlots == 0;
        if (level.tableauCapacity > 0 && !voidBoard)
            TryShow("tip_capacity", $"Columns cap at {level.tableauCapacity} cards this level — plan your stacks.");
        if (level.useAnomalies)
            TryShow("tip_anomaly", "Anomaly cards trigger special effects when sorted.");
        if (voidBoard)
        {
            string voidTip = "The Void: no foundations. Build a full category run at the bottom of a column to clear — Nebula reshuffles; Pull stays sealed.";
            if (!string.IsNullOrEmpty(level.dailyArchetypeId))
            {
                if (level.dailyArchetypeId.EndsWith(".Fog"))
                    voidTip = "Fog Void: thick mystery and no foundations. Astral Sight peels the fog; clear pure column runs.";
                else if (level.dailyArchetypeId.EndsWith(".Deep"))
                    voidTip = "Deep Void: four topics, no foundations. Lean on Nebula to reshuffle under the column cap.";
                else if (level.dailyArchetypeId.EndsWith(".Tight"))
                    voidTip = "Tight Void: brutal column caps and no foundations. Pure runs only — plan every stack.";
            }
            else if (level.tableauCapacity > 0)
                voidTip = $"The Void: cap {level.tableauCapacity}. Pure column runs only — Nebula reshuffles; Pull stays sealed.";
            TryShow("tip_void", voidTip);
        }
        else if (level.isDailyChallenge)
        {
            string eve = DailyChallengeManager.TomorrowVoidShortLabel();
            if (!string.IsNullOrEmpty(eve))
                TryShow("tip_void_eve_" + DailyChallengeManager.TodayYmd(),
                    $"Void eve — clear today's Archive. {eve} lands tomorrow (no foundations; Pull sealed).");
            else
            {
                int days = DailyChallengeManager.DaysUntilNextVoid();
                string next = days > 1 && days <= 3 ? DailyChallengeManager.NextVoidShortLabel() : null;
                if (!string.IsNullOrEmpty(next))
                    TryShow("tip_void_soon_" + DailyChallengeManager.TodayYmd(),
                        $"{next} in {days}d — keep your streak alive until then.");
            }

            if (ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasClearedDailyToday()
                && ProgressionManager.Instance.GetDailyStreak() > 0
                && DailyChallengeManager.HoursUntilLocalMidnight() <= 3)
            {
                int streak = ProgressionManager.Instance.GetDailyStreak();
                TryShow("tip_streak_clock_" + DailyChallengeManager.TodayYmd(),
                    $"{DailyRetentionCopy.DiesInClock(streak)} — one clear tonight saves it.");
            }
        }
        if (level.levelName != null &&
            (level.levelName.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0
             || level.levelName.IndexOf("Final Star", System.StringComparison.OrdinalIgnoreCase) >= 0
             || level.levelName.IndexOf("Nexus", System.StringComparison.OrdinalIgnoreCase) >= 0))
            TryShow("tip_boss", "Boss node — tighter stars, denser modifiers, bigger coin payout.");
    }
}
