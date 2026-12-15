using UnityEngine;
using TMPro;

/// <summary>
/// Refreshes Daily Challenge button / footer copy on the main menu without prefab rewiring.
/// Shows today's archetype name, Void callout, and streak status.
/// </summary>
public class DailyMenuBinder : MonoBehaviour
{
    /// <summary>Unscaled deadline — evening nudge waits so streak-break toast can finish.</summary>
    public static float SuppressNudgeUntilUnscaled;

    public static void Refresh(GameObject mainMenuPanel)
    {
        if (mainMenuPanel == null) return;

        string title = "DAILY ARCHIVE";
        string subtitle = "Today's shared puzzle";

        // Expire stale streaks before reading UI state (missed a day → at-risk would lie).
        bool streakBroken = ProgressionManager.Instance != null
            && ProgressionManager.Instance.ExpireBrokenDailyStreak();
        if (streakBroken)
        {
            string tipId = "streak_break_" + DailyChallengeManager.TodayYmd();
            if (ProgressionManager.Instance != null && !ProgressionManager.Instance.HasSeenTip(tipId))
            {
                ProgressionManager.Instance.MarkTipSeen(tipId);
                int best = ProgressionManager.Instance.GetBestDailyStreak();
                string voidTease = DailyRetentionCopy.UpcomingVoidTease();
                string msg;
                int daysToVoid = DailyChallengeManager.DaysUntilNextVoid();
                if (best > 1 && !string.IsNullOrEmpty(voidTease))
                    msg = $"Streak broken (best {best}). Clear today — {voidTease}.";
                else if (best > 1 && daysToVoid == 0)
                    msg = $"Streak broken (best {best}). Survive Void tonight.";
                else if (best > 1 && daysToVoid == 1)
                    msg = $"Streak broken (best {best}). Void eve — claim today.";
                else if (best > 1)
                    msg = $"Streak broken — best was {best}. Clear today to start again.";
                else if (!string.IsNullOrEmpty(voidTease))
                    msg = $"Streak broken. Clear today — {voidTease}.";
                else if (daysToVoid == 0)
                    msg = "Streak broken. Survive Void tonight.";
                else if (daysToVoid == 1)
                    msg = "Streak broken. Void eve — claim today.";
                else
                    msg = "Streak broken — clear today to start again.";
                PlayFeedbackToast.Ensure()?.Show(msg, 3.6f);
                MobileHaptics.Light();
                SuppressNudgeUntilUnscaled = Time.unscaledTime + 3.8f;
            }
        }

        int streak = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetDailyStreak() : 0;
        bool cleared = ProgressionManager.Instance != null && ProgressionManager.Instance.HasClearedDailyToday();

        if (DailyChallengeManager.Instance != null)
        {
            var brief = DailyChallengeManager.Instance.GetTodayBrief();
            title = brief.IsVoid ? VoidTitle(brief.VoidFlavor) : "DAILY ARCHIVE";
            if (cleared)
            {
                var tomorrow = DailyChallengeManager.Instance.GetBriefForDate(TomorrowYmd());
                string nextLabel = tomorrow.IsVoid
                    ? VoidShortLabel(tomorrow.VoidFlavor)
                    : ShortArchetypeLabel(tomorrow.Archetype);
                if (tomorrow.IsVoid)
                    subtitle = streak > 1
                        ? $"Cleared · streak {streak} · {nextLabel} tomorrow — prepare"
                        : $"Cleared · {nextLabel} tomorrow — prepare";
                else
                {
                    string soon = DailyRetentionCopy.UpcomingVoidTease();
                    if (streak == 2)
                        subtitle = !string.IsNullOrEmpty(soon)
                            ? $"Cleared · Triad tomorrow · {soon}"
                            : "Cleared · Triad tomorrow if you clear";
                    else if (streak == 6)
                        subtitle = !string.IsNullOrEmpty(soon)
                            ? $"Cleared · Week streak tomorrow · {soon}"
                            : "Cleared · Week streak tomorrow if you clear";
                    else if (!string.IsNullOrEmpty(soon))
                        subtitle = streak > 1
                            ? $"Cleared · streak {streak} · {soon}"
                            : $"Cleared · tomorrow: {nextLabel} · {soon}";
                    else
                        subtitle = streak > 1
                            ? $"Cleared · streak {streak} · tomorrow: {nextLabel}"
                            : $"Cleared · tomorrow: {nextLabel}";
                }
            }
            else if (streak > 0)
            {
                // Soft retention hook — streak breaks at local midnight if uncleared.
                string mode = brief.IsVoid
                    ? VoidShortLabel(brief.VoidFlavor)
                    : ShortArchetypeLabel(brief.Archetype);
                string milestone = NearMilestoneTease(streak);
                string voidTease = DailyRetentionCopy.UpcomingVoidTease();
                int hoursLeft = DailyChallengeManager.HoursUntilLocalMidnight();
                string clock = hoursLeft <= 6
                    ? $"{DailyChallengeManager.StreakClockLabel()} left"
                    : null;

                if (brief.IsVoid && !string.IsNullOrEmpty(clock))
                    subtitle = $"{mode} · streak {streak} · {clock} — pure runs";
                else if (brief.IsVoid)
                    subtitle = $"{mode} · streak {streak} at risk — pure runs only";
                else if (!string.IsNullOrEmpty(milestone) && !string.IsNullOrEmpty(clock))
                    subtitle = $"Streak {streak} · {milestone} · {clock}";
                else if (!string.IsNullOrEmpty(milestone) && !string.IsNullOrEmpty(voidTease))
                    subtitle = $"Streak {streak} at risk · {milestone} · {voidTease}";
                else if (!string.IsNullOrEmpty(milestone))
                    subtitle = $"Streak {streak} at risk · {milestone}";
                else if (!string.IsNullOrEmpty(voidTease) && !string.IsNullOrEmpty(clock))
                    subtitle = $"Streak {streak} · {clock} · {voidTease}";
                else if (!string.IsNullOrEmpty(voidTease))
                    subtitle = $"Streak {streak} at risk · {voidTease}";
                else if (!string.IsNullOrEmpty(clock))
                    subtitle = $"Streak {streak} · {clock} · {mode}";
                else
                    subtitle = $"Streak {streak} at risk · {mode}";
            }
            else if (brief.IsVoid)
                subtitle = $"{VoidShortLabel(brief.VoidFlavor)} — column clears only";
            else
            {
                int daysToVoid = DailyChallengeManager.DaysUntilNextVoid();
                string mode = ShortArchetypeLabel(brief.Archetype);
                string voidTease = DailyRetentionCopy.UpcomingVoidTease();
                if (daysToVoid <= 0)
                    subtitle = mode;
                else if (!string.IsNullOrEmpty(voidTease))
                    subtitle = $"{mode} · {voidTease}";
                else
                    subtitle = $"{mode} · Void in {daysToVoid}d";
            }
        }
        else if (cleared)
        {
            subtitle = streak > 1 ? $"Cleared · streak {streak}" : "Cleared today";
        }

        Transform btn = FindDeep(mainMenuPanel.transform, "DailyChallengeButton");
        ApplyButtonLabel(mainMenuPanel.transform, "DailyChallengeButton", title);
        TintDailyTitle(mainMenuPanel.transform, "DailyChallengeButton", title);
        EnsureOrSetSubtitle(mainMenuPanel.transform, "DailyChallengeButton", subtitle);

        bool streakAtRisk = !cleared && streak > 0;
        bool voidToday = DailyChallengeManager.Instance != null
            && DailyChallengeManager.Instance.GetTodayBrief().IsVoid;
        // Uncleared Void day pulses even at streak 0 — calendar tension without a streak yet.
        bool pulse = streakAtRisk || (!cleared && voidToday);
        if (btn != null)
        {
            bool hot = pulse && (
                streak == 2 || streak == 6 ||
                DailyChallengeManager.DaysUntilNextVoid() <= 3 ||
                DailyChallengeManager.HoursUntilLocalMidnight() <= 3 ||
                DailyChallengeManager.StreakClockLabel().EndsWith("m") ||
                voidToday);
            DailyStreakPulse.SetActive(btn.gameObject, pulse, hot);
        }
    }

    private static void TintDailyTitle(Transform root, string buttonName, string title)
    {
        Transform btn = FindDeep(root, buttonName);
        if (btn == null) return;
        TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp == null) return;
        // Skip the subtitle child if we hit it first — prefer the primary label.
        Transform sub = btn.Find("DailySubtitle");
        if (sub != null && tmp.transform == sub)
        {
            foreach (var t in btn.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (t != null && t.transform != sub) { tmp = t; break; }
            }
        }
        bool voidTitle = title.IndexOf("VOID", System.StringComparison.OrdinalIgnoreCase) >= 0;
        bool evePressure = !voidTitle && DailyChallengeManager.DaysUntilNextVoid() == 1;
        if (voidTitle)
            tmp.color = new Color(0.78f, 0.62f, 1f, 1f);
        else if (evePressure)
            tmp.color = new Color(0.85f, 0.72f, 1f, 1f);
        else
            tmp.color = Color.white;
    }

    /// <summary>One clear from Triad (3) or Week (7) — cheap retention tease.</summary>
    private static string NearMilestoneTease(int streak)
    {
        if (streak == 2) return "Triad in 1 clear";
        if (streak == 6) return "Week streak in 1 clear";
        return null;
    }

    private static string ShortArchetypeLabel(DailyChallengeManager.DailyArchetype arch)
    {
        switch (arch)
        {
            case DailyChallengeManager.DailyArchetype.TwinBeams: return "Twin Beams";
            case DailyChallengeManager.DailyArchetype.TripleVeil: return "Triple Veil";
            case DailyChallengeManager.DailyArchetype.CapSqueeze: return "Cap Squeeze";
            case DailyChallengeManager.DailyArchetype.LockArchive: return "Lock Archive";
            case DailyChallengeManager.DailyArchetype.WideSky: return "Wide Sky";
            case DailyChallengeManager.DailyArchetype.MysteryForge: return "Mystery Forge";
            case DailyChallengeManager.DailyArchetype.TheVoid: return "The Void";
            default: return "Today's puzzle";
        }
    }

    private static string VoidTitle(DailyChallengeManager.VoidVariant flavor)
    {
        switch (flavor)
        {
            case DailyChallengeManager.VoidVariant.Fog: return "DAILY · FOG VOID";
            case DailyChallengeManager.VoidVariant.Deep: return "DAILY · DEEP VOID";
            default: return "DAILY · TIGHT VOID";
        }
    }

    private static string VoidShortLabel(DailyChallengeManager.VoidVariant flavor)
    {
        switch (flavor)
        {
            case DailyChallengeManager.VoidVariant.Fog: return "Fog Void";
            case DailyChallengeManager.VoidVariant.Deep: return "Deep Void";
            default: return "Tight Void";
        }
    }

    private static int TomorrowYmd()
    {
        var dt = System.DateTime.Today.AddDays(1);
        return dt.Year * 10000 + dt.Month * 100 + dt.Day;
    }

    private static void ApplyButtonLabel(Transform root, string buttonName, string text)
    {
        Transform btn = FindDeep(root, buttonName);
        if (btn == null) return;
        TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null) tmp.text = text;
    }

    private static void EnsureOrSetSubtitle(Transform root, string buttonName, string subtitle)
    {
        Transform btn = FindDeep(root, buttonName);
        if (btn == null) return;

        Transform sub = btn.Find("DailySubtitle");
        TextMeshProUGUI tmp;
        if (sub == null)
        {
            GameObject go = new GameObject("DailySubtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(btn, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -4f);
            rt.sizeDelta = new Vector2(280f, 28f);
            tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = 14f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.75f, 0.85f, 1f, 0.9f);
            tmp.raycastTarget = false;
        }
        else
        {
            tmp = sub.GetComponent<TextMeshProUGUI>();
        }

        if (tmp != null)
        {
            tmp.text = subtitle;
            // Hot clock / Void eve — warmer subtitle without redesigning the button.
            bool hotCopy = subtitle.IndexOf("h left", System.StringComparison.OrdinalIgnoreCase) >= 0
                || subtitle.IndexOf("m left", System.StringComparison.OrdinalIgnoreCase) >= 0
                || subtitle.IndexOf("to midnight", System.StringComparison.OrdinalIgnoreCase) >= 0
                || subtitle.IndexOf("tonight", System.StringComparison.OrdinalIgnoreCase) >= 0
                || subtitle.IndexOf("prepare", System.StringComparison.OrdinalIgnoreCase) >= 0
                || subtitle.IndexOf("dies in", System.StringComparison.OrdinalIgnoreCase) >= 0
                || subtitle.IndexOf("Void tomorrow", System.StringComparison.OrdinalIgnoreCase) >= 0
                || subtitle.IndexOf("tomorrow", System.StringComparison.OrdinalIgnoreCase) >= 0
                    && subtitle.IndexOf("Void", System.StringComparison.OrdinalIgnoreCase) >= 0
                || subtitle.IndexOf("Tight Void", System.StringComparison.OrdinalIgnoreCase) >= 0
                || subtitle.IndexOf("Fog Void", System.StringComparison.OrdinalIgnoreCase) >= 0
                || subtitle.IndexOf("Deep Void", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool atRisk = subtitle.IndexOf("at risk", System.StringComparison.OrdinalIgnoreCase) >= 0
                || subtitle.IndexOf("Streak", System.StringComparison.OrdinalIgnoreCase) >= 0
                    && subtitle.IndexOf("Cleared", System.StringComparison.OrdinalIgnoreCase) < 0;
            if (hotCopy && atRisk)
                tmp.color = new Color(1f, 0.72f, 0.55f, 0.95f);
            else if (hotCopy)
                tmp.color = new Color(0.82f, 0.7f, 1f, 0.95f);
            else
                tmp.color = new Color(0.75f, 0.85f, 1f, 0.9f);
        }
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child != null && child.name == name) return child;
        }
        return null;
    }
}
