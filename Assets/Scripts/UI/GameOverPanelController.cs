using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Lose panel UX: actionable guidance + near-miss copy + Restart/MAP wiring.
/// ResumeFromLoseIfNeeded (manager) honors Undo/ability tips. No VFX — juice settle-in lives on GameOverPanelJuice.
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
    private Coroutine restartGateRoutine;

    void Awake()
    {
        CacheTexts();
    }

    void OnDisable()
    {
        EnsureRestartReady();
        boundManager = null;
    }

    /// <summary>Stop restart gate and restore Restart interactable + full alpha; keep MAP available.</summary>
    private void EnsureRestartReady()
    {
        if (restartGateRoutine != null)
        {
            StopCoroutine(restartGateRoutine);
            restartGateRoutine = null;
        }
        if (restartButton != null)
            restartButton.interactable = true;
        if (restartLabel != null)
        {
            Color c = restartLabel.color;
            c.a = 1f;
            restartLabel.color = c;
        }
        // MAP stays available for egress (same as during gate)
        if (menuButton != null)
            menuButton.interactable = true;
    }

    private void CacheTexts()
    {
        Transform title = FindDeep("TitleText");
        if (title != null)
        {
            titleText = title.GetComponent<TextMeshProUGUI>();
            RectTransform titleRt = title as RectTransform;
            if (titleRt != null)
                titleRt.sizeDelta = new Vector2(Mathf.Max(titleRt.sizeDelta.x, CelebrationCopy.TitleMinWidth), Mathf.Max(titleRt.sizeDelta.y, CelebrationCopy.TitleMinHeight));
            if (titleText != null)
            {
                titleText.enableAutoSizing = true;
                titleText.fontSizeMin = CelebrationCopy.LoseTitleFontSizeMin;
                titleText.fontSizeMax = CelebrationCopy.LoseTitleFontSizeMax;
                titleText.overflowMode = TextOverflowModes.Ellipsis;
                titleText.raycastTarget = false;
                titleText.alignment = TextAlignmentOptions.Center;
                titleText.characterSpacing = CelebrationCopy.TitleCharacterSpacing;
                titleText.enableWordWrapping = false;
            }
        }

        Transform sub = FindDeep("Subtext");
        if (sub != null)
        {
            subText = sub.GetComponent<TextMeshProUGUI>();
            RectTransform rt = sub as RectTransform;
            if (rt != null)
                rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, CelebrationCopy.SubtextMinWidth), Mathf.Max(rt.sizeDelta.y, CelebrationCopy.SubtextMinHeight));
            if (subText != null)
            {
                subText.enableAutoSizing = true;
                subText.fontSizeMin = CelebrationCopy.SubtextFontSizeMin;
                subText.fontSizeMax = CelebrationCopy.SubtextFontSizeMax;
                subText.alignment = TextAlignmentOptions.Center;
                subText.enableWordWrapping = true;
                subText.overflowMode = TextOverflowModes.Ellipsis;
                subText.maxVisibleLines = CelebrationCopy.SubtextMaxVisibleLines;
                subText.raycastTarget = false;
                subText.lineSpacing = CelebrationCopy.SubtextLineSpacing;
                subText.paragraphSpacing = CelebrationCopy.SubtextLineSpacing;
            }
        }

        Transform restart = FindDeep("RestartButton", "ButtonContainer/RestartButton");
        if (restart != null)
        {
            restartLabel = restart.GetComponentInChildren<TextMeshProUGUI>(true);
            PrepareCtaLabel(restartLabel);
            restartButton = restart.GetComponent<Button>();
        }

        Transform menu = FindDeep("MenuButton", "ButtonContainer/MenuButton");
        if (menu != null)
        {
            menuLabel = menu.GetComponentInChildren<TextMeshProUGUI>(true);
            PrepareCtaLabel(menuLabel);
            menuButton = menu.GetComponent<Button>();
        }
    }

    private static void PrepareCtaLabel(TextMeshProUGUI label)
    {
        if (label == null) return;
        label.enableAutoSizing = true;
        label.fontSizeMin = CelebrationCopy.CtaFontSizeMin;
        label.fontSizeMax = Mathf.Max(label.fontSizeMax, CelebrationCopy.CtaFontSizeMax);
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.enableWordWrapping = false;
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.Center;
    }

    private Transform FindDeep(params string[] paths)
    {
        foreach (string path in paths)
        {
            if (string.IsNullOrEmpty(path)) continue;
            Transform t = transform.Find(path);
            if (t != null) return t;
        }
        if (paths.Length == 0) return null;
        string leaf = paths[0];
        int slash = leaf.LastIndexOf('/');
        if (slash >= 0) leaf = leaf.Substring(slash + 1);
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == leaf) return t;
        }
        return null;
    }

    public void ShowGuidance(SolitaireManager manager)
    {
        if (titleText == null || subText == null) CacheTexts();
        if (manager != null && manager.victoryPanel != null)
            manager.victoryPanel.SetActive(false);
        VictoryPanelController.StopWinParticles(manager);
        boundManager = manager;
        WireButtons();
        EnsureRestartReady();

        bool canUndo = manager != null && manager.solitaireHistory != null && manager.solitaireHistory.CanUndo;
        int coins = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
        int abilityCost = CelebrationCopy.AbilityAffordCoinThreshold;
        AbilitySystem abilities = Object.FindAnyObjectByType<AbilitySystem>(FindObjectsInactive.Include);
        if (abilities != null && abilities.chargeCost > 0)
            abilityCost = abilities.chargeCost;
        bool canAbility = coins >= abilityCost;
        int remaining = RemainingCards(manager);
        bool nearMiss = remaining > 0 && remaining <= CelebrationCopy.NearMissRemainingCards;

        if (titleText != null)
        {
            titleText.text = CelebrationCopy.LoseTitle(nearMiss, remaining);
            titleText.color = nearMiss ? CelebrationCopy.CtaChaseColor : CelebrationCopy.TitleDefaultColor;
        }

        if (subText != null)
        {
            int moves = manager != null ? manager.moveCount : 0;
            string starNudge = "";
            if (manager?.activeLevel != null)
                starNudge = CelebrationCopy.LoseStarNudge(moves, manager.activeLevel.threeStarMoves, manager.activeLevel.twoStarMoves);
            subText.text = CelebrationCopy.LoseSubtext(canUndo, canAbility, remaining, nearMiss, moves, starNudge);
        }

        if (restartLabel != null)
            restartLabel.text = CelebrationCopy.LoseRestartLabel(nearMiss);

        if (menuLabel != null)
            menuLabel.text = CelebrationCopy.MapLabel;

        // Restart / FRESH DEAL reads as primary recovery; MAP is secondary egress
        if (restartLabel != null)
            restartLabel.color = nearMiss ? CelebrationCopy.CtaChaseColor : CelebrationCopy.LoseCtaPrimaryColor;
        if (menuLabel != null) menuLabel.color = CelebrationCopy.LoseCtaSecondaryColor;

        Transform rowParent = restartButton != null ? restartButton.transform.parent
            : (menuButton != null ? menuButton.transform.parent : null);
        HorizontalLayoutGroup row = rowParent != null ? rowParent.GetComponent<HorizontalLayoutGroup>() : null;
        if (row != null)
        {
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            row.childControlWidth = true;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = Mathf.Max(row.spacing, CelebrationCopy.CtaRowMinSpacing);
        }

        if (restartButton != null)
        {
            restartButton.transform.SetAsLastSibling();
            LayoutElement le = restartButton.GetComponent<LayoutElement>();
            if (le == null) le = restartButton.gameObject.AddComponent<LayoutElement>();
            float restartWidth = CelebrationCopy.RestartCtaPreferredWidth + (nearMiss ? CelebrationCopy.NearMissRestartWidthBump : 0f);
            le.preferredWidth = Mathf.Max(le.preferredWidth, restartWidth);
            le.minWidth = Mathf.Max(le.minWidth, CelebrationCopy.RestartCtaPreferredWidth * CelebrationCopy.CtaMinWidthFactor);
            le.flexibleWidth = CelebrationCopy.RestartCtaFlexibleWidth;
        }

        if (menuButton != null)
        {
            LayoutElement le = menuButton.GetComponent<LayoutElement>();
            if (le == null) le = menuButton.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = Mathf.Max(le.preferredWidth, CelebrationCopy.MapCtaPreferredWidth);
            le.minWidth = Mathf.Max(le.minWidth, CelebrationCopy.MapCtaPreferredWidth * CelebrationCopy.CtaMinWidthFactor);
            le.flexibleWidth = CelebrationCopy.MapCtaFlexibleWidth;
        }

        // Brief beat so SO CLOSE / guidance can be read before tapping Restart
        // (EnsureRestartReady already cleared any prior gate at ShowGuidance start)
        if (restartButton != null)
            restartGateRoutine = StartCoroutine(EnableRestartAfterBeat(restartButton, CelebrationCopy.LoseRestartGateSeconds));
    }

    private IEnumerator EnableRestartAfterBeat(Button btn, float delay)
    {
        btn.interactable = false;
        // MAP stays available during the brief Restart gate for egress
        if (menuButton != null) menuButton.interactable = true;
        Color labelColor = restartLabel != null ? restartLabel.color : Color.white;
        if (restartLabel != null)
        {
            Color dim = labelColor;
            dim.a = CelebrationCopy.GateDimAlpha;
            restartLabel.color = dim;
        }

        yield return new WaitForSeconds(Mathf.Clamp(
            delay,
            CelebrationCopy.LoseRestartGateMinSeconds,
            CelebrationCopy.LoseRestartGateMaxSeconds));

        if (btn != null) btn.interactable = true;
        if (restartLabel != null) restartLabel.color = labelColor;
        restartGateRoutine = null;
    }

    private void WireButtons()
    {
        if (buttonsWired) return;
        buttonsWired = true;

        // Replace prefab UnityEvents — Restart/MAP flow owned here (OpenSagaMap egress).
        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (menuButton != null)
        {
            menuButton.onClick.RemoveAllListeners();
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

    private static int RemainingCards(SolitaireManager manager)
    {
        if (manager == null || manager.totalCardsInCurrentGame <= 0) return 0;
        return Mathf.Max(0, manager.totalCardsInCurrentGame - manager.completedCardsCount);
    }

    public static void AttachAndShow(GameObject panel, SolitaireManager manager)
    {
        if (panel == null) return;
        // Mutual exclusive with victory before activate (same as ShowGuidance / Present)
        if (manager != null && manager.victoryPanel != null)
            manager.victoryPanel.SetActive(false);
        // Activate before ShowGuidance so Restart-gate coroutine can StartCoroutine
        // (inactive GameObjects cannot run coroutines — mirrors Victory Present order).
        panel.SetActive(true);
        GameOverPanelController ctrl = panel.GetComponent<GameOverPanelController>();
        if (ctrl == null) ctrl = panel.AddComponent<GameOverPanelController>();
        ctrl.ShowGuidance(manager);
    }
}
