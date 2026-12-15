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
        // Only surface active modifiers — goal/stars already live in the header chrome
        bool boss = level.levelName != null && (
            level.levelName.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0
            || level.levelName.IndexOf("Final Star", System.StringComparison.OrdinalIgnoreCase) >= 0
            || level.levelName.IndexOf("Apex", System.StringComparison.OrdinalIgnoreCase) >= 0);
        if (boss) lines.Add("Boss node");
        if (locks > 0) lines.Add($"Locked foundations ×{locks}");
        if (cap > 0) lines.Add($"Column cap {cap}");
        if (level.useMysteryCards) lines.Add("Mystery cards");
        if (level.useAnomalies) lines.Add("Anomalies");
        if (level.foundationSlots == 0) lines.Add("The Void — clear in columns");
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
                // Single compact strip — stay out of the tableau
                rt.anchoredPosition = landscape ? new Vector2(6f, -32f) : new Vector2(10f, -64f);
                rt.sizeDelta = new Vector2(landscape ? 640f : 560f, landscape ? 22f : 30f);
                if (label != null)
                {
                    label.fontSize = landscape ? 12.5f : 15f;
                    label.enableWordWrapping = false;
                    label.overflowMode = TextOverflowModes.Ellipsis;
                }
            }
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
