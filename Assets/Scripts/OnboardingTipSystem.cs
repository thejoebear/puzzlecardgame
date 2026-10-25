using UnityEngine;
using TMPro;

public class OnboardingTipSystem : MonoBehaviour
{
    public static OnboardingTipSystem Instance;

    public GameObject tipPanel;
    public TextMeshProUGUI tipText;

    void Awake()
    {
        Instance = this;
        if (tipPanel != null) tipPanel.SetActive(false);
    }

    public void TryShow(string tipId, string message)
    {
        if (string.IsNullOrEmpty(tipId) || string.IsNullOrEmpty(message)) return;
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.HasSeenTip(tipId)) return;

        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.MarkTipSeen(tipId);

        if (tipPanel != null && tipText != null)
        {
            tipText.text = message;
            tipPanel.SetActive(true);
            CancelInvoke(nameof(Hide));
            Invoke(nameof(Hide), 3.5f);
        }
        else
        {
            Debug.Log($"<color=cyan>[Tip]</color> {message}");
        }
    }

    public void Hide()
    {
        if (tipPanel != null) tipPanel.SetActive(false);
    }

    public void NotifyLevelStarted(LevelData level)
    {
        if (level == null) return;
        if (level.isBossLevel)
            TryShow("tip_boss", "Boss level — tougher deck, stricter stars, bigger rewards.");
        if (SolitaireRules.Active.strictSequencing || level.strictSequencing)
            TryShow("tip_sequence", "Build foundations in order: START (1), then 2, 3, 4… Watch the hint above each slot.");
        if (SolitaireRules.Active.descendingTableau || level.descendingTableau)
            TryShow("tip_descend", "In columns, stack the same category going down in rank (put 4 on 5).");
        if (SolitaireRules.Active.restrictEmptyTableau || level.restrictEmptyTableau)
            TryShow("tip_empty", "Empty columns only take START (1) — or a category's highest card.");
        if (level.foundationOnlyClear || SolitaireRules.Active.strictSequencing)
            TryShow("tip_foundation_clear", "Finish each category on a foundation. Columns won't auto-clear once that rule is on.");
        if (level.useMysteryCards)
            TryShow("tip_mystery", "Mystery cards hide their category until revealed.");
        if (level.lockedFoundationSlots > 0)
            TryShow("tip_locks", "Some foundations are locked — complete a category to unlock the next.");
        if (level.tableauCapacity > 0)
            TryShow("tip_capacity", "Tableau columns have a height limit this level.");
        if (level.useAnomalies)
            TryShow("tip_anomaly", "Anomaly cards trigger special effects when played.");
        if (level.levelEvent != LevelEventType.None)
            TryShow("tip_event", $"Event: {FormatEvent(level.levelEvent)}");
    }

    private static string FormatEvent(LevelEventType e)
    {
        switch (e)
        {
            case LevelEventType.TwinFoundations: return "Twin Foundations — only two slots.";
            case LevelEventType.VeilWorld: return "Veil World — heavy mystery.";
            case LevelEventType.CrowdedSky: return "Crowded Sky — tighter column capacity.";
            case LevelEventType.AnomalyStorm: return "Anomaly Storm — more anomalies.";
            default: return e.ToString();
        }
    }
}
