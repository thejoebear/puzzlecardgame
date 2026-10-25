using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class ModifierHud : MonoBehaviour
{
    public TextMeshProUGUI label;

    public void ShowForLevel(LevelData level)
    {
        ShowForLevel(level, null);
    }

    public void ShowForLevel(LevelData level, SolitaireManager manager)
    {
        if (label == null || level == null) return;

        EnsureReadableLayout();

        var lines = new List<string>();
        if (level.isBossLevel)
            lines.Add("BOSS LEVEL");

        var rules = SolitaireRules.Active;
        bool seq = rules.strictSequencing || level.strictSequencing;
        bool desc = rules.descendingTableau || level.descendingTableau;
        bool empty = rules.restrictEmptyTableau || level.restrictEmptyTableau;
        bool fOnly = (manager != null && manager.activeFoundationOnlyClear) || level.foundationOnlyClear;
        int cap = manager != null ? manager.activeTableauCapacity : level.tableauCapacity;
        int locks = manager != null ? manager.activeLockedSlots : level.lockedFoundationSlots;

        if (seq)
            lines.Add("Foundations: build in order — START (1), then 2, 3, 4…");
        if (desc)
            lines.Add("Columns: stack same category going DOWN in rank (5 on 6, 4 on 5…)");
        if (empty)
            lines.Add("Empty columns: only START (1) or a category's highest card");
        if (fOnly)
            lines.Add("Clear sets on foundations only — columns won't auto-clear");
        if (locks > 0)
            lines.Add($"Locked foundations: {locks} (clear a set to unlock the next)");
        if (cap > 0)
            lines.Add($"Column height limit: {cap} cards");
        if (level.useMysteryCards)
            lines.Add($"Mystery cards: {Mathf.RoundToInt(level.mysteryChance * 100)}% start hidden");
        if (level.useAnomalies)
            lines.Add("Anomaly cards: special effects when sorted");
        if (level.levelEvent != LevelEventType.None)
            lines.Add(FormatEvent(level.levelEvent));

        bool show = lines.Count > 0;
        label.text = show ? string.Join("\n", lines) : "";
        label.gameObject.SetActive(show);
        gameObject.SetActive(show);

        if (show)
        {
            var rt = transform as RectTransform;
            if (rt != null)
                rt.sizeDelta = new Vector2(960f, Mathf.Max(40f, 22f + lines.Count * 22f));
        }
    }

    private void EnsureReadableLayout()
    {
        if (label == null) return;
        label.alignment = TextAlignmentOptions.Top;
        label.enableWordWrapping = true;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.fontSize = 18f;
        label.lineSpacing = -8f;
        label.color = new Color(0.92f, 0.95f, 1f, 0.98f);
        label.raycastTarget = false;
    }

    private static string FormatEvent(LevelEventType e)
    {
        switch (e)
        {
            case LevelEventType.TwinFoundations: return "Event: only two foundation slots";
            case LevelEventType.VeilWorld: return "Event: heavy mystery fog";
            case LevelEventType.CrowdedSky: return "Event: tighter column capacity";
            case LevelEventType.AnomalyStorm: return "Event: more anomalies";
            default: return $"Event: {e}";
        }
    }
}
