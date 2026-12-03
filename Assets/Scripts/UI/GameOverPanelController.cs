using UnityEngine;
using TMPro;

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

        if (titleText != null)
            titleText.text = "NO MORE MOVES";

        if (subText == null) return;

        if (canUndo)
            subText.text = "Try Undo to rewind, or spend Astral Coins on an ability — then Restart if needed.";
        else if (canAbility)
            subText.text = "Spend Astral Coins on Astral Sight, Gravitational Pull, or Nebula — or Restart for a fresh deal.";
        else
            subText.text = "Out of moves. Restart for a new solvable deal, or earn coins on wins to unlock abilities.";
    }

    public static void AttachAndShow(GameObject panel, SolitaireManager manager)
    {
        if (panel == null) return;
        GameOverPanelController ctrl = panel.GetComponent<GameOverPanelController>();
        if (ctrl == null) ctrl = panel.AddComponent<GameOverPanelController>();
        ctrl.ShowGuidance(manager);
    }
}
