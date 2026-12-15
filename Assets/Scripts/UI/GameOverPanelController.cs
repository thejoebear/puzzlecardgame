using UnityEngine;
using TMPro;
using System.Collections;

/// <summary>
/// Softens game-over with actionable guidance (undo / abilities / restart).
/// Hooks existing TitleText / Subtext children on GameOverPanel.
/// </summary>
public class GameOverPanelController : MonoBehaviour
{
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI subText;

    void Awake()
    {
        CacheTexts();
    }

    private void CacheTexts()
    {
        Transform title = transform.Find("TitleText");
        if (title != null) titleText = title.GetComponent<TextMeshProUGUI>();

        Transform sub = transform.Find("Subtext");
        if (sub != null) subText = sub.GetComponent<TextMeshProUGUI>();
    }

    public void ShowGuidance(SolitaireManager manager)
    {
        if (titleText == null || subText == null) CacheTexts();

        bool canUndo = manager != null && manager.solitaireHistory != null && manager.solitaireHistory.CanUndo;
        int coins = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
        bool canAbility = coins >= 5;

        bool isDaily = manager != null && manager.activeLevel != null && manager.activeLevel.isDailyChallenge;
        bool isVoid = manager != null && manager.activeLevel != null &&
            (manager.activeLevel.isTheVoid || manager.activeLevel.foundationSlots == 0);

        if (titleText != null)
        {
            if (isVoid)
            {
                string aid = manager.activeLevel != null ? manager.activeLevel.dailyArchetypeId : null;
                if (!string.IsNullOrEmpty(aid) && aid.EndsWith(".Fog")) titleText.text = "FOG VOID JAMMED";
                else if (!string.IsNullOrEmpty(aid) && aid.EndsWith(".Deep")) titleText.text = "DEEP VOID JAMMED";
                else if (!string.IsNullOrEmpty(aid) && aid.EndsWith(".Tight")) titleText.text = "TIGHT VOID JAMMED";
                else titleText.text = "VOID JAMMED";
            }
            else if (isDaily)
            {
                string aid = manager.activeLevel != null ? manager.activeLevel.dailyArchetypeId : null;
                if (aid == "CapSqueeze") titleText.text = "CAP SQUEEZE STALLED";
                else if (aid == "LockArchive") titleText.text = "LOCK ARCHIVE STALLED";
                else if (aid == "MysteryForge") titleText.text = "FORGE STALLED";
                else if (aid == "TripleVeil") titleText.text = "VEIL STALLED";
                else if (aid == "TwinBeams") titleText.text = "BEAMS STALLED";
                else if (aid == "WideSky") titleText.text = "WIDE SKY STALLED";
                else titleText.text = "ARCHIVE STALLED";
            }
            else titleText.text = "NO MORE MOVES";
            LandscapePanelFit.EnsureOn(gameObject);
            StartCoroutine(PopTitle(titleText.transform));
        }

        if (subText == null) return;

        int streak = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetDailyStreak() : 0;
        bool cleared = ProgressionManager.Instance != null && ProgressionManager.Instance.HasClearedDailyToday();
        string anxiety = BuildStreakAnxiety(streak, cleared);

        if (isVoid)
        {
            if (canUndo)
                subText.text = "Columns locked up. Undo, Nebula, or Astral Sight — Pull stays sealed." + anxiety;
            else if (canAbility)
                subText.text = "No foundations. Nebula reshuffles; Sight peels mystery — or Restart." + anxiety;
            else
                subText.text = "The Void ate your moves. Restart for a fresh deal." + anxiety;
            return;
        }

        if (isDaily)
        {
            string aid = manager.activeLevel != null ? manager.activeLevel.dailyArchetypeId : null;
            string recover;
            if (aid == "CapSqueeze")
                recover = canUndo
                    ? "Cap Squeeze stalled — Undo before the column fills."
                    : (canAbility ? "Cap Squeeze — Nebula or Sight, then carve space." : "Cap Squeeze — Restart for a leaner deal.");
            else if (aid == "LockArchive")
                recover = canUndo
                    ? "Locks jammed the Archive — Undo or clear a category."
                    : (canAbility ? "Lock Archive — Pull/Sight to pry a slot open." : "Lock Archive — Restart for a fresh lock layout.");
            else if (aid == "MysteryForge")
                recover = canUndo
                    ? "Forge fogged out — Undo or Astral Sight."
                    : (canAbility ? "Mystery Forge — Sight peels fog; Nebula reshuffles." : "Mystery Forge — Restart for a new mist deal.");
            else if (aid == "TripleVeil")
                recover = canUndo
                    ? "Veil stalled — Undo or peel mystery with Sight."
                    : (canAbility ? "Triple Veil — Sight first, then stack clean." : "Triple Veil — Restart for a clearer fog deal.");
            else if (aid == "TwinBeams")
                recover = canUndo
                    ? "Beams stalled — Undo; two topics leave little slack."
                    : (canAbility ? "Twin Beams — Pull or Nebula to reopen lanes." : "Twin Beams — Restart for a fresh two-topic deal.");
            else if (aid == "WideSky")
                recover = canUndo
                    ? "Wide Sky stalled — Undo; four topics need tidy stacks."
                    : (canAbility ? "Wide Sky — Nebula reshuffles the open board." : "Wide Sky — Restart for another open deal.");
            else if (canUndo)
                recover = "Archive stalled. Undo or spend coins on an ability.";
            else if (canAbility)
                recover = "Sight, Pull, or Nebula — or Restart for a fresh deal.";
            else
                recover = "Out of moves on today's puzzle. Restart for a new deal.";
            subText.text = recover + anxiety;
            return;
        }

        if (canUndo)
            subText.text = "Try Undo to rewind, or spend Astral Coins on an ability — then Restart if needed.";
        else if (canAbility)
            subText.text = "Spend Astral Coins on Astral Sight, Gravitational Pull, or Nebula — or Restart for a fresh deal.";
        else
            subText.text = "Out of moves. Restart for a new solvable deal, or earn coins on wins to unlock abilities.";

        // Point at the best recovery: Undo → Abilities → Restart
        if (canUndo)
            HighlightRecoveryButton("UndoButton", 0.2f, 3.8f);
        else if (canAbility)
            PulseAbilityBar();
        HighlightRecoveryButton("RestartButton", canUndo ? 0.1f : 0.14f, canUndo ? 2.6f : 3.2f);
    }

    private static void PulseAbilityBar()
    {
        GameObject bar = GameObject.Find("AbilityBar");
        if (bar == null) return;
        foreach (var juice in bar.GetComponentsInChildren<UIButtonJuice>(true))
            juice.SetPulse(true);
        // Also pulse any bare Buttons that lack juice yet
        foreach (var btn in bar.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            if (!btn.interactable) continue;
            var juice = btn.GetComponent<UIButtonJuice>();
            if (juice == null) juice = btn.gameObject.AddComponent<UIButtonJuice>();
            juice.SetPulse(true);
        }
    }

    private static void HighlightRecoveryButton(string buttonName, float pulseAmount = 0.1f, float pulseSpeed = 2.8f)
    {
        if (string.IsNullOrEmpty(buttonName)) return;
        GameObject go = GameObject.Find(buttonName);
        if (go == null) return;
        var juice = go.GetComponent<UIButtonJuice>();
        if (juice == null) juice = go.AddComponent<UIButtonJuice>();
        juice.pulseScaleAmount = pulseAmount;
        juice.pulseSpeed = pulseSpeed;
        juice.SetPulse(true);
    }

    private IEnumerator PopTitle(Transform title)
    {
        if (title == null) yield break;
        Vector3 baseScale = Vector3.one;
        title.localScale = baseScale * 0.64f;
        float elapsed = 0f;
        while (elapsed < 0.28f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.28f);
            float s = Mathf.Lerp(0.64f, 1.16f, t);
            if (t > 0.7f) s = Mathf.Lerp(1.16f, 1f, (t - 0.7f) / 0.3f);
            title.localScale = baseScale * s;
            yield return null;
        }
        title.localScale = baseScale;
    }

    /// <summary>Streak-loss anxiety for Daily/Void lose screens (toast/UI copy only — not celebration panel).</summary>
    private static string BuildStreakAnxiety(int streak, bool clearedToday)
    {
        if (clearedToday || streak <= 0) return " Practice run — streak already safe.";
        int hours = DailyChallengeManager.HoursUntilLocalMidnight();
        string voidTease = DailyRetentionCopy.UpcomingVoidTease();
        // Void day: tease already says "… tonight" — don't double "then …".
        bool voidTonight = DailyChallengeManager.DaysUntilNextVoid() == 0;
        if (hours <= 3 && !string.IsNullOrEmpty(voidTease) && !voidTonight)
            return $" {DailyRetentionCopy.DiesInClock(streak)} — then {voidTease}.";
        if (hours <= 3 && voidTonight)
            return $" {DailyRetentionCopy.DiesInClock(streak)} — {voidTease}.";
        if (hours <= 3)
            return $" {DailyRetentionCopy.DiesInClock(streak)} — clear once tonight.";
        if (!string.IsNullOrEmpty(voidTease) && streak >= 2)
            return $" Streak {streak} on the line — {voidTease}.";
        if (streak >= 5)
            return $" Streak {streak} is on the line until midnight.";
        if (streak >= 3)
            return $" Streak {streak} is on the line until midnight.";
        return $" Streak {streak} waits for a clear.";
    }

    public static void AttachAndShow(GameObject panel, SolitaireManager manager)
    {
        if (panel == null) return;
        LandscapePanelFit.EnsureOn(panel);
        GameOverPanelController ctrl = panel.GetComponent<GameOverPanelController>();
        if (ctrl == null) ctrl = panel.AddComponent<GameOverPanelController>();
        ctrl.ShowGuidance(manager);
    }
}
