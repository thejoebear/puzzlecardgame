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
            if (ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasClearedDailyToday()
                && ProgressionManager.Instance.GetDailyStreak() > 0
                && DailyChallengeManager.HoursUntilLocalMidnight() <= 6)
            {
                int streak = ProgressionManager.Instance.GetDailyStreak();
                voidTip += $" {DailyRetentionCopy.DiesInClock(streak)}.";
            }
            TryShow("tip_void", voidTip);
        }
        else if (level.isDailyChallenge)
        {
            // Once-per-archetype Daily tips (calendar tease still once/day).
            if (level.dailyArchetypeId == "CapSqueeze")
                TryShow("tip_daily_capsqueeze",
                    "Cap Squeeze: columns are height-capped — carve space before you jam.");
            else if (level.dailyArchetypeId == "LockArchive")
                TryShow("tip_daily_lockarchive",
                    "Lock Archive: some foundations start locked — clear a category to pry the next open.");
            else if (level.dailyArchetypeId == "MysteryForge")
                TryShow("tip_daily_mysteryforge",
                    "Mystery Forge: heavy fog under a soft column squeeze — Sight first.");
            else if (level.dailyArchetypeId == "TwinBeams")
                TryShow("tip_daily_twinbeams",
                    "Twin Beams: two topics only — every stack has to earn its keep.");
            else if (level.dailyArchetypeId == "TripleVeil")
                TryShow("tip_daily_tripleveil",
                    "Triple Veil: three topics under mystery — Astral Sight pays off.");
            else if (level.dailyArchetypeId == "WideSky")
                TryShow("tip_daily_widesky",
                    "Wide Sky: four topics, open board — race the move targets.");

            string voidTease = DailyRetentionCopy.UpcomingVoidTease();
            if (!string.IsNullOrEmpty(voidTease))
                TryShow("tip_void_soon_" + DailyChallengeManager.TodayYmd(),
                    $"{voidTease} — clear today's Archive to keep the streak (Void: no foundations; Pull sealed).");

            if (ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasClearedDailyToday()
                && ProgressionManager.Instance.GetDailyStreak() > 0
                && DailyChallengeManager.HoursUntilLocalMidnight() <= 6)
            {
                int streak = ProgressionManager.Instance.GetDailyStreak();
                string voidTease = DailyRetentionCopy.UpcomingVoidTease();
                string msg = $"{DailyRetentionCopy.DiesInClock(streak)} — one clear tonight saves it.";
                if (!string.IsNullOrEmpty(voidTease)
                    && voidTease.IndexOf("tonight", System.StringComparison.OrdinalIgnoreCase) < 0)
                    msg += $" {voidTease}.";
                TryShow("tip_streak_clock_" + DailyChallengeManager.TodayYmd(), msg);
            }
        }
        if (level.levelName != null &&
            (level.levelName.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0
             || level.levelName.IndexOf("Final Star", System.StringComparison.OrdinalIgnoreCase) >= 0
             || level.levelName.IndexOf("Nexus", System.StringComparison.OrdinalIgnoreCase) >= 0))
            TryShow("tip_boss", "Boss node — tighter stars, denser modifiers, bigger coin payout.");
    }
}
