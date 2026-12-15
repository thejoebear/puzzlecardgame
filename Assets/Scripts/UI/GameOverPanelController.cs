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

    /// <summary>
    /// Undo/ability resume: clear restart gate, blank copy, drop bind, hide panel so play feels immediate.
    /// Prefer this over raw SetActive(false) so a mid-gate Restart never fires into play
    /// and stale lose copy never flashes under the resumed board.
    /// </summary>
    public void DismissForResume()
    {
        EnsureRestartReady();
        // Blank copy before hide — next ShowGuidance owns fresh text; avoids one-frame stale flash
        if (titleText != null)
        {
            titleText.text = "";
            titleText.characterSpacing = CelebrationCopy.TitleCharacterSpacing;
        }
        if (subText != null)
        {
            subText.text = "";
            subText.maxVisibleLines = CelebrationCopy.SubtextMaxVisibleLines;
        }
        if (restartLabel != null) restartLabel.text = "";
        if (menuLabel != null) menuLabel.text = "";
        if (restartButton != null) restartButton.interactable = false;
        if (menuButton != null) menuButton.interactable = false;
        boundManager = null;
        gameObject.SetActive(false);
    }

    /// <summary>Resume-from-lose helper: dismiss via controller when present.</summary>
    public static void DismissIfShowing(GameObject panel)
    {
        // activeSelf: panel may be on while a parent canvas is mid-toggle
        if (panel == null || !panel.activeSelf) return;
        GameOverPanelController ctrl = panel.GetComponent<GameOverPanelController>();
        if (ctrl != null)
            ctrl.DismissForResume();
        else
            panel.SetActive(false);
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
        CelebrationCopy.SetLabelAlpha(restartLabel, 1f);
        // MAP stays available for egress (same as during gate)
        if (menuButton != null)
            menuButton.interactable = true;
    }

    private void CacheTexts()
    {
        Transform title = FindDeep(CelebrationCopy.LoseTitleTextName);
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

        Transform sub = FindDeep(CelebrationCopy.LoseSubtextName);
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

        Transform restart = FindDeep(CelebrationCopy.RestartButtonName, CelebrationCopy.ButtonContainerPrefix + CelebrationCopy.RestartButtonName);
        if (restart != null)
        {
            restartLabel = restart.GetComponentInChildren<TextMeshProUGUI>(true);
            CelebrationCopy.PrepareCtaLabel(restartLabel);
            restartButton = restart.GetComponent<Button>();
        }

        Transform menu = FindDeep(CelebrationCopy.MenuButtonName, CelebrationCopy.ButtonContainerPrefix + CelebrationCopy.MenuButtonName);
        if (menu != null)
        {
            menuLabel = menu.GetComponentInChildren<TextMeshProUGUI>(true);
            CelebrationCopy.PrepareCtaLabel(menuLabel);
            menuButton = menu.GetComponent<Button>();
        }
    }

    private Transform FindDeep(params string[] paths) => CelebrationCopy.FindDeep(this, paths);

    public void ShowGuidance(SolitaireManager manager)
    {
        if (titleText == null || subText == null) CacheTexts();
        // Mutual exclusion: hide victory (stops tip stagger via OnDisable) before lose owns overlay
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
        bool canAbility = CelebrationCopy.CanAffordAbility(coins, abilityCost);
        int remaining = CelebrationCopy.RemainingCards(
            manager != null ? manager.totalCardsInCurrentGame : 0,
            manager != null ? manager.completedCardsCount : 0);
        bool nearMiss = CelebrationCopy.IsNearMiss(remaining);
        bool isDaily = manager?.levelManager != null
            && CelebrationCopy.IsDailyLevel(manager.levelManager.currentLevelIndex);

        if (titleText != null)
        {
            titleText.text = CelebrationCopy.LoseTitle(nearMiss, remaining, isDaily);
            titleText.color = CelebrationCopy.LoseTitleColor(nearMiss);
            // Counted / Daily-prefixed titles need tighter tracking than SO CLOSE / NO MORE MOVES
            bool tightTitle = CelebrationCopy.IsCountedNearMiss(nearMiss, remaining)
                || (isDaily && nearMiss);
            titleText.characterSpacing = tightTitle
                ? CelebrationCopy.TitleCharacterSpacing * 0.5f
                : CelebrationCopy.TitleCharacterSpacing;
        }

        if (subText != null)
        {
            int moves = manager != null ? manager.moveCount : 0;
            string starNudge = "";
            if (manager?.activeLevel != null)
                starNudge = CelebrationCopy.LoseStarNudge(moves, manager.activeLevel.threeStarMoves, manager.activeLevel.twoStarMoves);
            subText.maxVisibleLines = nearMiss
                ? CelebrationCopy.SubtextMaxVisibleLinesNearMiss
                : CelebrationCopy.SubtextMaxVisibleLines;
            subText.text = CelebrationCopy.LoseSubtext(
                canUndo, canAbility, remaining, nearMiss, moves, starNudge, isDaily);
        }

        // First-loss panel copy (once) — warmer title; celebration CTAs stay below.
        bool early = FirstSessionHook.Instance != null && FirstSessionHook.Instance.IsEarlySession();
        bool firstLoss = FirstSessionHook.Instance != null && FirstSessionHook.Instance.IsFirstLossPending();
        if (FirstSessionHook.Instance != null
            && FirstSessionHook.Instance.TryGetFirstLossPanelCopy(out string lossTitle, out string lossSub, canUndo, canAbility))
        {
            if (titleText != null) titleText.text = lossTitle;
            if (subText != null) subText.text = lossSub;
        }
        FirstSessionHook.Instance?.NotifyGameOver(manager);

        if (restartLabel != null)
        {
            CelebrationCopy.PrepareCtaLabel(restartLabel);
            // Early / first-loss: RETRY DEAL; else celebration near-miss / Daily labels.
            if (firstLoss || early)
                restartLabel.text = "RETRY DEAL";
            else
                restartLabel.text = CelebrationCopy.LoseRestartLabel(nearMiss, isDaily);
        }

        if (menuLabel != null)
        {
            CelebrationCopy.PrepareCtaLabel(menuLabel);
            menuLabel.text = CelebrationCopy.MapLabel;
        }

        // Restart / FRESH DEAL reads as primary recovery; MAP is secondary egress
        if (restartLabel != null)
            restartLabel.color = CelebrationCopy.LoseRestartCtaColor(nearMiss);
        if (menuLabel != null)
            menuLabel.color = CelebrationCopy.LoseMapCtaColor(nearMiss);

        Transform rowParent = restartButton != null ? restartButton.transform.parent
            : (menuButton != null ? menuButton.transform.parent : null);
        HorizontalLayoutGroup row = rowParent != null ? rowParent.GetComponent<HorizontalLayoutGroup>() : null;
        CelebrationCopy.ApplyCtaRowLayout(row);

        // Trailing sibling reads as primary: FRESH DEAL / RESTART; MAP stays secondary egress
        if (menuButton != null)
            menuButton.transform.SetAsFirstSibling();
        if (restartButton != null)
        {
            restartButton.transform.SetAsLastSibling();
            CelebrationCopy.ApplyCtaLayoutElement(
                restartButton.gameObject,
                CelebrationCopy.RestartCtaWidth(nearMiss, isDaily),
                CelebrationCopy.RestartCtaFlexibleWidth);
        }

        if (menuButton != null)
        {
            CelebrationCopy.ApplyCtaLayoutElement(menuButton.gameObject, CelebrationCopy.MapCtaPreferredWidth, CelebrationCopy.MapCtaFlexibleWidth);
        }

        // Near-miss: FRESH DEAL stays ready (chase-primary parity with victory CHASE CTAs).
        // Default lose: brief beat so guidance can be read before Restart.
        // (EnsureRestartReady already cleared any prior gate at ShowGuidance start)
        if (restartButton != null)
        {
            if (CelebrationCopy.ShouldGateLoseRestart(nearMiss))
                restartGateRoutine = StartCoroutine(EnableRestartAfterBeat(restartButton, CelebrationCopy.LoseRestartGateSeconds));
            else
                EnsureRestartReady();
        }

        // Point at the best recovery: Undo → Abilities → Restart (first-session punchier).
        if (canUndo)
            StartCoroutine(HighlightRecoveryTimed(
                "UndoButton",
                firstLoss ? 0.28f : 0.2f,
                firstLoss ? 4.4f : 3.8f,
                firstLoss ? 4.8f : 3.6f));
        else if (canAbility)
            StartCoroutine(PulseAbilityBarTimed(firstLoss ? 4.6f : 3.8f));
        float restartPulse = firstLoss
            ? (canUndo ? 0.2f : 0.26f)
            : (canUndo ? 0.1f : 0.14f);
        float restartSpeed = firstLoss
            ? (canUndo ? 3.6f : 4.0f)
            : (canUndo ? 2.6f : 3.2f);
        StartCoroutine(HighlightRecoveryTimed(
            "RestartButton",
            restartPulse,
            restartSpeed,
            firstLoss ? 5.0f : 3.8f));
    }

    private IEnumerator PulseAbilityBarTimed(float seconds)
    {
        GameObject bar = GameObject.Find("AbilityBar");
        if (bar == null) yield break;
        var juices = new System.Collections.Generic.List<UIButtonJuice>();
        foreach (var juice in bar.GetComponentsInChildren<UIButtonJuice>(true))
        {
            juice.SetPulse(true);
            juices.Add(juice);
        }
        foreach (var btn in bar.GetComponentsInChildren<Button>(true))
        {
            if (!btn.interactable) continue;
            var juice = btn.GetComponent<UIButtonJuice>();
            if (juice == null) juice = btn.gameObject.AddComponent<UIButtonJuice>();
            juice.SetPulse(true);
            if (!juices.Contains(juice)) juices.Add(juice);
        }
        yield return new WaitForSecondsRealtime(seconds);
        foreach (var juice in juices)
        {
            if (juice != null) juice.SetPulse(false);
        }
    }

    private IEnumerator HighlightRecoveryTimed(string buttonName, float pulseAmount, float pulseSpeed, float seconds)
    {
        if (string.IsNullOrEmpty(buttonName)) yield break;
        GameObject go = GameObject.Find(buttonName);
        if (go == null) yield break;
        var juice = go.GetComponent<UIButtonJuice>();
        if (juice == null) juice = go.AddComponent<UIButtonJuice>();
        juice.pulseScaleAmount = pulseAmount;
        juice.pulseSpeed = pulseSpeed;
        juice.SetPulse(true);
        yield return new WaitForSecondsRealtime(seconds);
        if (juice != null) juice.SetPulse(false);
    }

    private IEnumerator EnableRestartAfterBeat(Button btn, float delay)
    {
        btn.interactable = false;
        // MAP stays available during the brief Restart gate for egress
        if (menuButton != null) menuButton.interactable = true;
        Color labelColor = restartLabel != null ? restartLabel.color : Color.white;
        CelebrationCopy.SetLabelAlpha(restartLabel, CelebrationCopy.GateDimAlpha);

        // Scaled WaitForSeconds — same clock as the rest of board/UI timing
        yield return new WaitForSeconds(CelebrationCopy.ClampLoseRestartGateSeconds(delay));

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
        EnsureRestartReady();
        SolitaireManager mgr = boundManager;
        if (mgr == null) return;
        // Hide before deal so prefab lose copy never flashes under InitializeGame
        gameObject.SetActive(false);
        boundManager = null;
        VictoryPanelController.StopWinParticles(mgr);
        mgr.RestartRound();
    }

    private void OnMapClicked()
    {
        EnsureRestartReady();
        SolitaireManager mgr = boundManager;
        boundManager = null;
        gameObject.SetActive(false);
        if (mgr != null)
            mgr.ReturnToMap();
        else
            VictoryPanelController.OpenSagaMap(null);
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
        LandscapePanelFit.EnsureOn(panel);
        GameOverPanelController ctrl = panel.GetComponent<GameOverPanelController>();
        if (ctrl == null) ctrl = panel.AddComponent<GameOverPanelController>();
        ctrl.ShowGuidance(manager);
    }
}
