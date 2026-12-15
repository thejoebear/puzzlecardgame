using UnityEngine;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Compact in-run reminder of active puzzle modifiers. Created at runtime under the board HUD
/// so it works without scene wiring.
/// </summary>
public class ModifierHud : MonoBehaviour
{
    public static ModifierHud Instance { get; private set; }

    private TextMeshProUGUI label;
    private CanvasGroup canvasGroup;

    public static ModifierHud Ensure()
    {
        if (Instance != null) return Instance;

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return null;

        GameObject go = new GameObject("ModifierHud", typeof(RectTransform), typeof(CanvasGroup), typeof(ModifierHud));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(20f, -88f);
        rt.sizeDelta = new Vector2(420f, 120f);

        GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 20f; // Readable on landscape phone at arm's length
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.enableWordWrapping = true;
        tmp.color = new Color(0.95f, 0.97f, 1f, 0.98f);
        tmp.raycastTarget = false;

        ModifierHud hud = go.GetComponent<ModifierHud>();
        hud.label = tmp;
        hud.canvasGroup = go.GetComponent<CanvasGroup>();
        hud.canvasGroup.blocksRaycasts = false;
        Instance = hud;
        go.SetActive(false);
        return hud;
    }

    public void ShowForLevel(LevelData level, SolitaireManager manager = null)
    {
        if (label == null || level == null)
        {
            gameObject.SetActive(false);
            return;
        }

        int cap = manager != null ? manager.activeTableauCapacity : level.tableauCapacity;
        int locks = manager != null ? manager.activeLockedSlots : level.lockedFoundationSlots;

        var lines = new List<string>();
        // Compact strip — goal/stars live in header chrome; Daily/Void lead when active.
        if (level.isDailyChallenge)
        {
            if (!string.IsNullOrEmpty(level.dailyArchetypeId))
                lines.Add(PrettifyArchetype(level.dailyArchetypeId));
            else if (level.isTheVoid || level.foundationSlots == 0)
                lines.Add("The Void");
            else
                lines.Add("Daily Archive");

            // Compact streak clock + short Void calendar — toast/menu own the loud anxiety.
            if (ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasClearedDailyToday())
            {
                int streak = ProgressionManager.Instance.GetDailyStreak();
                if (streak > 0)
                    lines.Add(DailyRetentionCopy.AtRiskClock(streak));
                string voidTease = DailyRetentionCopy.UpcomingVoidTease();
                if (!string.IsNullOrEmpty(voidTease)
                    && !(level.isTheVoid || level.foundationSlots == 0))
                    lines.Add(voidTease);
            }
        }

        bool boss = !level.isDailyChallenge && level.levelName != null && (
            level.levelName.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0
            || level.levelName.IndexOf("Final Star", System.StringComparison.OrdinalIgnoreCase) >= 0
            || level.levelName.IndexOf("Apex", System.StringComparison.OrdinalIgnoreCase) >= 0);
        if (boss) lines.Add("Boss node");
        if (locks > 0) lines.Add($"Locked foundations ×{locks}");
        bool voidBoard = level.isTheVoid || level.foundationSlots == 0;
        if (cap > 0)
            lines.Add(voidBoard ? $"Void cap {cap}" : $"Column cap {cap}");
        if (level.useMysteryCards) lines.Add("Mystery cards");
        if (level.useAnomalies) lines.Add("Anomalies");
        if (voidBoard)
        {
            lines.Add(level.isDailyChallenge ? "Pure runs only" : "The Void — clear in columns");
            if (level.isDailyChallenge) lines.Add("Pull sealed");
        }
        if (level.isNebulaNode && !boss) lines.Add("Nebula fog");

        bool show = lines.Count > 0;
        label.text = show ? string.Join(" · ", lines) : "";
        gameObject.SetActive(show);
        if (show)
        {
            RectTransform rt = transform as RectTransform;
            if (rt != null)
            {
                bool landscape = Screen.width > Screen.height;
                // Sit under the taller readable header band — stay out of the tableau
                rt.anchoredPosition = landscape ? new Vector2(8f, -64f) : new Vector2(8f, -72f);
                rt.sizeDelta = new Vector2(landscape ? 620f : 580f, landscape ? 22f : 28f);
                if (label != null)
                {
                    label.fontSize = landscape ? 13.5f : 15f;
                    label.enableWordWrapping = false;
                    label.overflowMode = TextOverflowModes.Ellipsis;
                    bool hotClock = label.text.IndexOf("streak", System.StringComparison.OrdinalIgnoreCase) >= 0
                        && (DailyChallengeManager.HoursUntilLocalMidnight() <= 3
                            || DailyChallengeManager.DaysUntilNextVoid() <= 1);
                    bool voidLead = level.isTheVoid || level.foundationSlots == 0;
                    if (hotClock)
                        label.color = new Color(1f, 0.78f, 0.62f, 0.98f);
                    else if (voidLead)
                        label.color = new Color(0.82f, 0.72f, 1f, 0.98f);
                    else
                        label.color = new Color(0.95f, 0.97f, 1f, 0.98f);
                }
            }
        }
    }

    private static string PrettifyArchetype(string id)
    {
        if (string.IsNullOrEmpty(id)) return "Daily";
        switch (id)
        {
            case "TwinBeams": return "Twin Beams";
            case "TripleVeil": return "Triple Veil";
            case "CapSqueeze": return "Cap Squeeze";
            case "LockArchive": return "Lock Archive";
            case "WideSky": return "Wide Sky";
            case "MysteryForge": return "Mystery Forge";
            case "TheVoid": return "The Void";
            case "TheVoid.Tight": return "Tight Void";
            case "TheVoid.Fog": return "Fog Void";
            case "TheVoid.Deep": return "Deep Void";
            default: return id;
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
