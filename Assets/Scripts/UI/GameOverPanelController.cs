using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Lose panel UX: actionable guidance + near-miss copy + button wiring.
/// No VFX — juice settle-in lives on GameOverPanelJuice.
/// </summary>
public class GameOverPanelController : MonoBehaviour
{
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI subText;
    private TextMeshProUGUI restartLabel;
    private TextMeshProUGUI menuLabel;
    private Button restartButton;
    private Button menuButton;
    private SolitaireManager boundManager;
    private bool buttonsWired;

    void Awake()
    {
        CacheTexts();
    }

    private void CacheTexts()
    {
        Transform title = transform.Find("TitleText");
        if (title == null)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "TitleText") { title = t; break; }
            }
        }
        if (title != null) titleText = title.GetComponent<TextMeshProUGUI>();

        Transform sub = transform.Find("Subtext");
        if (sub == null)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Subtext") { sub = t; break; }
            }
        }
        if (sub != null)
        {
            subText = sub.GetComponent<TextMeshProUGUI>();
            RectTransform rt = sub as RectTransform;
            if (rt != null)
                rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 560f), Mathf.Max(rt.sizeDelta.y, 90f));
            if (subText != null)
            {
                subText.enableAutoSizing = true;
                subText.fontSizeMin = 16f;
                subText.fontSizeMax = 28f;
                subText.alignment = TextAlignmentOptions.Center;
                subText.enableWordWrapping = true;
            }
        }

        Transform restart = transform.Find("RestartButton");
        if (restart == null) restart = transform.Find("ButtonContainer/RestartButton");
        if (restart != null)
        {
            restartLabel = restart.GetComponentInChildren<TextMeshProUGUI>(true);
            restartButton = restart.GetComponent<Button>();
        }

        Transform menu = transform.Find("MenuButton");
        if (menu == null) menu = transform.Find("ButtonContainer/MenuButton");
        if (menu != null)
        {
            menuLabel = menu.GetComponentInChildren<TextMeshProUGUI>(true);
            menuButton = menu.GetComponent<Button>();
        }
    }

    public void ShowGuidance(SolitaireManager manager)
    {
        if (titleText == null || subText == null) CacheTexts();
        boundManager = manager;
        WireButtons();

        bool canUndo = manager != null && manager.solitaireHistory != null && manager.solitaireHistory.CanUndo;
        int coins = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
        bool canAbility = coins >= 5;
        int remaining = RemainingCards(manager);
        bool nearMiss = remaining > 0 && remaining <= 8;

        if (titleText != null)
            titleText.text = CelebrationCopy.LoseTitle(nearMiss);

        if (subText != null)
            subText.text = BuildSubtext(canUndo, canAbility, remaining, nearMiss, manager);

        if (restartLabel != null)
            restartLabel.text = CelebrationCopy.LoseRestartLabel(nearMiss);

        if (menuLabel != null)
            menuLabel.text = "MAP";

        // Restart reads as primary recovery; MAP is secondary egress
        Color primary = new Color(1f, 0.92f, 0.78f, 1f);
        Color secondary = new Color(0.75f, 0.8f, 0.9f, 0.9f);
        if (restartLabel != null) restartLabel.color = primary;
        if (menuLabel != null) menuLabel.color = secondary;

        if (restartButton != null)
            restartButton.transform.SetAsLastSibling();
    }

    private void WireButtons()
    {
        if (buttonsWired) return;
        buttonsWired = true;

        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(OnRestartClicked);
            restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (menuButton != null)
        {
            menuButton.onClick.RemoveListener(OnMapClicked);
            menuButton.onClick.AddListener(OnMapClicked);
        }
    }

    private void OnRestartClicked()
    {
        if (boundManager != null)
            boundManager.RestartRound();
    }

    private void OnMapClicked()
    {
        if (boundManager != null)
            boundManager.ReturnToMap();
        else
            VictoryPanelController.OpenSagaMap(null);
    }

    private static string BuildSubtext(bool canUndo, bool canAbility, int remaining, bool nearMiss, SolitaireManager manager)
    {
        string near = nearMiss
            ? $"Only {remaining} card{(remaining == 1 ? "" : "s")} left on the table. "
            : "";

        string movesLine = manager != null ? $" Ended at {manager.moveCount} moves." : "";
        string starNudge = StarNudge(manager);

        if (canUndo && nearMiss)
            return near + "Hit Undo on the HUD — you can still salvage this clear." + movesLine + starNudge;

        if (canUndo)
            return near + "Undo to rewind, or spend Astral Coins on an ability — then Restart if needed." + movesLine + starNudge;

        if (canAbility && nearMiss)
            return near + "A well-timed ability might finish it — or take a Fresh Deal." + movesLine + starNudge;

        if (canAbility)
            return near + "Spend Astral Coins on Astral Sight, Gravitational Pull, or Nebula — or Restart for a fresh deal." + movesLine + starNudge;

        return near + "Out of moves. Restart for a new solvable deal, or clear a level to earn coins for abilities." + movesLine + starNudge;
    }

    private static string StarNudge(SolitaireManager manager)
    {
        if (manager?.activeLevel == null) return "";
        int moves = manager.moveCount;
        int three = manager.activeLevel.threeStarMoves;
        int two = manager.activeLevel.twoStarMoves;

        if (moves <= three)
            return $" You were still inside the 3★ line ({three} moves).";
        if (moves <= two)
            return $" You were still inside the 2★ line ({two} moves).";
        return "";
    }

    private static int RemainingCards(SolitaireManager manager)
    {
        if (manager == null || manager.totalCardsInCurrentGame <= 0) return 0;
        return Mathf.Max(0, manager.totalCardsInCurrentGame - manager.completedCardsCount);
    }

    public static void AttachAndShow(GameObject panel, SolitaireManager manager)
    {
        if (panel == null) return;
        GameOverPanelController ctrl = panel.GetComponent<GameOverPanelController>();
        if (ctrl == null) ctrl = panel.AddComponent<GameOverPanelController>();
        ctrl.ShowGuidance(manager);
        panel.SetActive(true);
    }
}
