using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Win celebration UX: headline / star summary / next-level CTA copy and flow.
/// Text, CTA wiring (Next/Replay), and layout only — juice VFX lives on FeelFeedback / VictoryPanelJuice.
/// </summary>
public class VictoryPanelController : MonoBehaviour
{
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI starRatingText;
    private TextMeshProUGUI nextLabel;
    private TextMeshProUGUI replayLabel;
    private Transform nextButton;
    private Transform replayButton;

    private enum ContinueMode
    {
        NextLevel,
        OpenMap
    }

    private ContinueMode continueMode = ContinueMode.NextLevel;
    private Coroutine continueGateRoutine;
    private Coroutine summaryTipRevealRoutine;
    private string pendingFullSummary;
    private SolitaireManager boundManager;
    private bool buttonsWired;

    void Awake()
    {
        Cache();
    }

    void OnDisable()
    {
        // Clear any mid-gate dim / disabled Next so the next Present starts clean
        EnsureContinueReady();
        EnsureSummaryTipsReady();
        ResetContinueMode();
        boundManager = null;
        // Stop mid-roll / mid-ignition coroutines so the next Present starts clean.
        // Visual ignite only — juice owns SFX inside VictoryStarIgnition; we only halt the coroutine.
        MoveCountRoller roller = GetComponentInChildren<MoveCountRoller>(true);
        if (roller != null)
        {
            roller.StopAllCoroutines();
            // Reset mid-pop scale so the next Present doesn't inherit a stuck scale
            if (roller.moveText != null)
                roller.moveText.transform.localScale = Vector3.one;
        }
        VictoryStarIgnition ignition = GetComponentInChildren<VictoryStarIgnition>(true);
        if (ignition != null) ignition.StopAllCoroutines();
    }

    private void Cache()
    {
        Transform title = FindDeep(CelebrationCopy.VictoryTitleName);
        if (title != null)
        {
            titleText = title.GetComponent<TextMeshProUGUI>();
            RectTransform titleRt = title as RectTransform;
            if (titleRt != null)
                titleRt.sizeDelta = new Vector2(Mathf.Max(titleRt.sizeDelta.x, CelebrationCopy.TitleMinWidth), Mathf.Max(titleRt.sizeDelta.y, CelebrationCopy.TitleMinHeight));
            if (titleText != null)
            {
                titleText.enableAutoSizing = true;
                titleText.fontSizeMin = CelebrationCopy.TitleFontSizeMin;
                titleText.fontSizeMax = Mathf.Max(titleText.fontSizeMax, CelebrationCopy.TitleFontSizeMax);
                titleText.overflowMode = TextOverflowModes.Ellipsis;
                titleText.raycastTarget = false;
                titleText.alignment = TextAlignmentOptions.Center;
                titleText.characterSpacing = CelebrationCopy.TitleCharacterSpacing;
                titleText.enableWordWrapping = false;
            }
        }

        Transform stars = FindDeep(CelebrationCopy.StarRatingTextName);
        if (stars != null)
        {
            // Prefab may ship inactive; celebration copy needs it visible
            stars.gameObject.SetActive(true);
            starRatingText = stars.GetComponent<TextMeshProUGUI>();
            RectTransform rt = stars as RectTransform;
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, CelebrationCopy.StarSummaryMinWidth), Mathf.Max(rt.sizeDelta.y, CelebrationCopy.StarSummaryMinHeight));
                // Sit just under the title / above buttons without fighting aura art
                if (Mathf.Approximately(rt.anchoredPosition.x, 0f) && Mathf.Abs(rt.anchoredPosition.y) < 1f)
                    rt.anchoredPosition = new Vector2(0f, CelebrationCopy.StarSummaryFallbackY);
            }
            if (starRatingText != null)
            {
                starRatingText.enableAutoSizing = true;
                starRatingText.fontSizeMin = CelebrationCopy.SummaryFontSizeMin;
                starRatingText.fontSizeMax = CelebrationCopy.SummaryFontSizeMax;
                starRatingText.enableWordWrapping = true;
                starRatingText.overflowMode = TextOverflowModes.Ellipsis;
                starRatingText.maxVisibleLines = CelebrationCopy.SummaryMaxLines;
                starRatingText.raycastTarget = false;
                starRatingText.alignment = TextAlignmentOptions.Center;
                starRatingText.lineSpacing = CelebrationCopy.SummaryLineSpacing;
                starRatingText.paragraphSpacing = CelebrationCopy.SummaryLineSpacing;
            }
        }

        nextButton = FindDeep(CelebrationCopy.NextLevelButtonName, CelebrationCopy.ButtonContainerPrefix + CelebrationCopy.NextLevelButtonName);
        if (nextButton != null)
        {
            nextLabel = nextButton.GetComponentInChildren<TextMeshProUGUI>(true);
            CelebrationCopy.PrepareCtaLabel(nextLabel);
        }

        replayButton = FindDeep(CelebrationCopy.PlayAgainButtonName, CelebrationCopy.ButtonContainerPrefix + CelebrationCopy.PlayAgainButtonName);
        if (replayButton != null)
        {
            replayLabel = replayButton.GetComponentInChildren<TextMeshProUGUI>(true);
            CelebrationCopy.PrepareCtaLabel(replayLabel);
        }
    }

    private Transform FindDeep(params string[] paths) => CelebrationCopy.FindDeep(this, paths);

    public void Present(SolitaireManager manager, int stars, int coinsEarned, int previousBestStars = 0)
    {
        if (titleText == null) Cache();
        // Clear lose copy/gates cleanly before victory owns the overlay
        if (manager != null)
            GameOverPanelController.DismissIfShowing(manager.gameOverPanel);
        gameObject.SetActive(true);
        stars = CelebrationCopy.ClampStars(stars);
        coinsEarned = Mathf.Max(0, coinsEarned);
        previousBestStars = CelebrationCopy.ClampStars(previousBestStars);

        bool isDaily = manager?.levelManager != null
            && CelebrationCopy.IsDailyLevel(manager.levelManager.currentLevelIndex);
        bool isBoss = IsBossNode(manager);
        bool hasNext = HasNextCampaignLevel(manager);

        ApplyMoveReadout(manager);
        bool coinReadoutActive = ApplyCoinReadout(coinsEarned);
        ApplyStarIgnition(stars);

        ApplyHeadline(stars, isDaily, isBoss, hasNext);
        ApplyStarSummary(stars, coinsEarned, manager, previousBestStars, hasNext, coinReadoutActive);
        boundManager = manager;
        // Clear any prior settle gate before rewiring CTAs (re-Present while still active)
        EnsureContinueReady();
        WireButtons();
        ApplyContinueCta(manager, isDaily, hasNext, stars);
        ApplyReplayLabel(isDaily, stars, previousBestStars);
        bool inviteStarChase = CelebrationCopy.InvitesStarChase(stars);
        bool finaleChaseMap = CelebrationCopy.IsFinaleChaseMap(hasNext, isDaily, stars);
        bool dailyChasePrimary = CelebrationCopy.IsDailyChasePrimary(isDaily, stars);
        PromoteContinueButton(dailyChasePrimary, isDaily);
        ApplyCtaEmphasis(inviteStarChase, finaleChaseMap, dailyChasePrimary);
        // Chase-primary beats: CHASE DAILY (replay) or CHASE ON MAP (finale Next) — no settle gate
        if (CelebrationCopy.ShouldGateContinue(isDaily, hasNext, stars))
            GateContinueUntilStarsSettle(stars);
        else
            EnsureContinueReady();
    }

    /// <summary>Stop continue gate and restore Next interactable + full alpha; keep Replay available.</summary>
    private void EnsureContinueReady()
    {
        if (continueGateRoutine != null)
        {
            StopCoroutine(continueGateRoutine);
            continueGateRoutine = null;
        }
        if (nextButton != null)
        {
            Button btn = nextButton.GetComponent<Button>();
            if (btn != null) btn.interactable = true;
        }
        CelebrationCopy.SetLabelAlpha(nextLabel, 1f);
        // Replay / CHASE STARS / CHASE DAILY stays available (same as during gate)
        if (replayButton != null)
        {
            Button replayBtn = replayButton.GetComponent<Button>();
            if (replayBtn != null) replayBtn.interactable = true;
        }
    }

    /// <summary>Clear OpenMap sticky mode when the panel hides so a later NextLevel is not hijacked.</summary>
    private void ResetContinueMode()
    {
        continueMode = ContinueMode.NextLevel;
    }

    private void WireButtons()
    {
        if (buttonsWired) return;
        buttonsWired = true;

        // Replace prefab UnityEvents so Continue respects OpenMap vs NextLevel
        // and Replay always uses RestartRound (celebration owns CTA flow).
        if (nextButton != null)
        {
            Button btn = nextButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(OnContinueClicked);
            }
        }

        if (replayButton != null)
        {
            Button btn = replayButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(OnReplayClicked);
            }
        }
    }

    private void OnContinueClicked()
    {
        EnsureContinueReady();
        SolitaireManager mgr = boundManager;
        if (mgr == null) return;

        // Resolve OpenMap while continueMode is still sticky; then clear panel state
        if (continueMode == ContinueMode.OpenMap)
        {
            ResetContinueMode();
            boundManager = null;
            OpenSagaMap(mgr);
            return;
        }

        // Hide before next deal so prefab defaults never flash under InitializeGame
        gameObject.SetActive(false);
        ResetContinueMode();
        boundManager = null;
        StopWinParticles(mgr);
        mgr.NextLevel();
    }

    private void OnReplayClicked()
    {
        EnsureContinueReady();
        SolitaireManager mgr = boundManager;
        if (mgr == null) return;
        gameObject.SetActive(false);
        ResetContinueMode();
        boundManager = null;
        StopWinParticles(mgr);
        mgr.RestartRound();
    }

    private void ApplyMoveReadout(SolitaireManager manager)
    {
        string moveFormat = CelebrationCopy.MoveFormatFallback;
        if (manager?.activeLevel != null)
            moveFormat = CelebrationCopy.MoveFormat(manager.activeLevel.threeStarMoves, manager.activeLevel.twoStarMoves);

        MoveCountRoller roller = GetComponentInChildren<MoveCountRoller>(true);
        TextMeshProUGUI moveText = FindDeep(CelebrationCopy.MoveCountTextName)?.GetComponent<TextMeshProUGUI>();
        if (moveText != null)
        {
            RectTransform moveRt = moveText.transform as RectTransform;
            if (moveRt != null)
                moveRt.sizeDelta = new Vector2(Mathf.Max(moveRt.sizeDelta.x, CelebrationCopy.MoveReadoutMinWidth), Mathf.Max(moveRt.sizeDelta.y, CelebrationCopy.MoveReadoutMinHeight));
            moveText.enableAutoSizing = true;
            moveText.fontSizeMin = CelebrationCopy.MoveFontSizeMin;
            moveText.fontSizeMax = CelebrationCopy.MoveFontSizeMax;
            moveText.raycastTarget = false;
            moveText.overflowMode = TextOverflowModes.Ellipsis;
            moveText.enableWordWrapping = false;
            moveText.alignment = TextAlignmentOptions.Center;
        }

        int moves = manager != null ? manager.moveCount : 0;
        if (roller != null)
        {
            roller.labelFormat = moveFormat;
            if (roller.moveText == null) roller.moveText = moveText;
            if (roller.moveText != null)
                roller.moveText.transform.localScale = Vector3.one;
            roller.RollTo(moves);
        }
        else if (moveText != null)
        {
            moveText.text = string.Format(moveFormat, moves);
        }
    }

    /// <returns>True when CoinsEarnedText is showing the award (summary should omit coins).</returns>
    private bool ApplyCoinReadout(int coinsEarned)
    {
        Transform coinGroup = FindDeep(CelebrationCopy.CoinsEarnedTextName);
        if (coinGroup == null) return false;
        bool show = CelebrationCopy.HasCoinAward(coinsEarned);
        coinGroup.gameObject.SetActive(show);
        if (!show) return false;
        TextMeshProUGUI coinText = coinGroup.GetComponentInChildren<TextMeshProUGUI>(true);
        if (coinText != null)
        {
            coinText.raycastTarget = false;
            coinText.text = CelebrationCopy.CoinsLine(coinsEarned);
        }
        return true;
    }

    private void ApplyStarIgnition(int stars)
    {
        // Visual ignite only — juice owns SFX/VFX hooks inside VictoryStarIgnition when present
        VictoryStarIgnition ignition = GetComponentInChildren<VictoryStarIgnition>(true);
        if (ignition != null)
            ignition.IgniteStars(stars);
    }

    private void ApplyHeadline(int stars, bool isDaily, bool isBoss, bool hasNext)
    {
        if (titleText == null) return;
        titleText.text = CelebrationCopy.VictoryHeadline(stars, isDaily, isBoss, hasNext);
        // Perfect → primary gold; under-perfect → chase tint (invites star climb)
        titleText.color = CelebrationCopy.VictoryHeadlineColor(stars);
    }

    private void ApplyStarSummary(int stars, int coinsEarned, SolitaireManager manager, int previousBestStars, bool hasNext, bool coinReadoutOwnsAward = false)
    {
        if (starRatingText == null) return;
        // Stop prior stagger without snapping to full — we're about to show grade-only
        EnsureSummaryTipsReady(snapToFull: false);

        bool isDaily = manager?.levelManager != null
            && CelebrationCopy.IsDailyLevel(manager.levelManager.currentLevelIndex);
        int levelIndex = manager?.levelManager != null ? manager.levelManager.currentLevelIndex : -1;
        string bestLine = CelebrationCopy.BestLine(stars, previousBestStars, levelIndex);
        string thresholdHint = BuildThresholdHint(stars, manager);
        bool isBoss = IsBossNode(manager);
        string unlockLine = CelebrationCopy.ResolveUnlockLine(hasNext, previousBestStars, stars);
        string dailyLine = CelebrationCopy.ResolveDailyLine(isDaily, stars);
        string finaleLine = CelebrationCopy.FinaleLine(hasNext, isDaily, stars);
        string bossLine = CelebrationCopy.ResolveBossLine(isBoss, stars, finaleLine);

        // Grade only during ignition; best + chase/unlock tips after settle (no tip/star-pop overlap).
        // Full text stays SummaryMaxLines-capped; tips are the remainder after the grade line.
        string gradeLine = CelebrationCopy.GradeSummaryLine(stars, coinsEarned, includeCoins: !coinReadoutOwnsAward);
        string immediate = CelebrationCopy.BuildStarSummaryImmediate(gradeLine);
        string full = CelebrationCopy.BuildStarSummaryText(
            gradeLine, bestLine, thresholdHint, bossLine, dailyLine, unlockLine, finaleLine);
        // Cap visible lines to grade during ignition so tips cannot paint under star pops
        starRatingText.maxVisibleLines = 1;
        starRatingText.text = immediate;

        if (string.IsNullOrEmpty(full) || string.Equals(immediate, full, System.StringComparison.Ordinal))
        {
            starRatingText.maxVisibleLines = CelebrationCopy.SummaryMaxLines;
            pendingFullSummary = null;
            return;
        }

        pendingFullSummary = full;
        VictoryStarIgnition ignition = GetComponentInChildren<VictoryStarIgnition>(true);
        float delay = CelebrationCopy.ContinueGateFallbackSeconds;
        if (ignition != null)
            delay = CelebrationCopy.SummaryTipRevealFromIgnition(
                ignition.initialDelay, ignition.delayBetweenStars, ignition.popDuration, stars);
        summaryTipRevealRoutine = StartCoroutine(RevealSummaryTipsAfterBeat(immediate, full, delay));
    }

    /// <summary>
    /// Stop mid-reveal. Snap to full when canceling mid-flight for egress;
    /// skip snap when Present is about to paint grade-only for a fresh ignition.
    /// </summary>
    private void EnsureSummaryTipsReady(bool snapToFull = true)
    {
        if (summaryTipRevealRoutine != null)
        {
            StopCoroutine(summaryTipRevealRoutine);
            summaryTipRevealRoutine = null;
            if (snapToFull && starRatingText != null)
            {
                starRatingText.maxVisibleLines = CelebrationCopy.SummaryMaxLines;
                if (!string.IsNullOrEmpty(pendingFullSummary))
                    starRatingText.text = pendingFullSummary;
            }
        }
        pendingFullSummary = null;
    }

    /// <summary>
    /// After ignition settle: append tip lines one-by-one so chase/unlock copy paces under star pops.
    /// </summary>
    private IEnumerator RevealSummaryTipsAfterBeat(string immediateSummary, string fullSummary, float delay)
    {
        yield return new WaitForSeconds(CelebrationCopy.ClampSummaryTipRevealSeconds(delay));
        if (starRatingText == null || string.IsNullOrEmpty(fullSummary))
        {
            summaryTipRevealRoutine = null;
            pendingFullSummary = null;
            yield break;
        }

        starRatingText.maxVisibleLines = CelebrationCopy.SummaryMaxLines;

        string[] fullLines = fullSummary.Split(
            new[] { CelebrationCopy.SummaryLineBreak }, System.StringSplitOptions.None);
        int shown = 0;
        if (!string.IsNullOrEmpty(immediateSummary))
        {
            string[] immediateLines = immediateSummary.Split(
                new[] { CelebrationCopy.SummaryLineBreak }, System.StringSplitOptions.None);
            shown = immediateLines.Length;
        }

        float stagger = CelebrationCopy.ClampSummaryTipStaggerSeconds(CelebrationCopy.SummaryTipStaggerSeconds);
        for (int i = shown; i < fullLines.Length; i++)
        {
            starRatingText.text = string.Join(CelebrationCopy.SummaryLineBreak, fullLines, 0, i + 1);
            if (i < fullLines.Length - 1)
                yield return new WaitForSeconds(stagger);
        }

        summaryTipRevealRoutine = null;
        pendingFullSummary = null;
    }

    private static string BuildThresholdHint(int stars, SolitaireManager manager)
    {
        if (manager == null || manager.activeLevel == null) return null;
        LevelData level = manager.activeLevel;
        bool isDaily = manager.levelManager != null
            && CelebrationCopy.IsDailyLevel(manager.levelManager.currentLevelIndex);
        return CelebrationCopy.ThresholdHint(
            stars, manager.moveCount, level.threeStarMoves, level.twoStarMoves, isDaily);
    }

    private void ApplyContinueCta(SolitaireManager manager, bool isDaily, bool hasNext, int stars)
    {
        if (nextButton == null) return;

        bool isBoss = IsBossNode(manager);
        continueMode = CelebrationCopy.IsCampaignAdvance(hasNext, isDaily)
            ? ContinueMode.NextLevel
            : ContinueMode.OpenMap;
        nextButton.gameObject.SetActive(true);

        if (nextLabel == null) return;

        string nextName = null;
        bool nextIsBoss = false;
        if (hasNext && manager?.levelManager != null)
        {
            int nextIdx = manager.levelManager.currentLevelIndex + 1;
            nextName = ShortLevelName(manager, nextIdx);
            nextIsBoss = CelebrationCopy.IsBossIndex(nextIdx);
        }

        int levelIndex = manager?.levelManager != null ? manager.levelManager.currentLevelIndex : 0;
        CelebrationCopy.PrepareCtaLabel(nextLabel);
        nextLabel.text = CelebrationCopy.ContinueLabel(isDaily, isBoss, hasNext, stars, nextName, levelIndex, nextIsBoss);
    }

    private void ApplyReplayLabel(bool isDaily, int stars, int previousBestStars)
    {
        if (replayLabel == null) return;
        CelebrationCopy.PrepareCtaLabel(replayLabel);
        replayLabel.text = CelebrationCopy.ReplayLabel(isDaily, stars, previousBestStars);
    }

    private void PromoteContinueButton(bool dailyChasePrimary = false, bool isDaily = false)
    {
        if (nextButton == null || replayButton == null) return;
        // Trailing sibling reads as primary: CHASE DAILY on under-perfect daily, else Next/Map
        if (dailyChasePrimary)
            replayButton.SetAsLastSibling();
        else
            nextButton.SetAsLastSibling();

        HorizontalLayoutGroup row = nextButton.parent != null
            ? nextButton.parent.GetComponent<HorizontalLayoutGroup>()
            : null;
        CelebrationCopy.ApplyCtaRowLayout(row);

        if (dailyChasePrimary)
        {
            // Daily under-perfect: CHASE DAILY owns primary width; TO THE MAP reads as egress
            CelebrationCopy.ApplyCtaLayoutElement(
                replayButton.gameObject,
                CelebrationCopy.ReplayCtaWidth(true),
                CelebrationCopy.NextCtaFlexibleWidth);
            CelebrationCopy.ApplyCtaLayoutElement(
                nextButton.gameObject,
                CelebrationCopy.MapCtaPreferredWidth,
                CelebrationCopy.MapCtaFlexibleWidth);
            return;
        }

        // Daily perfect: TO THE MAP primary width; REPLAY DAILY compact secondary
        if (isDaily)
        {
            CelebrationCopy.ApplyCtaLayoutElement(
                nextButton.gameObject,
                CelebrationCopy.NextCtaPreferredWidth,
                CelebrationCopy.NextCtaFlexibleWidth);
            CelebrationCopy.ApplyCtaLayoutElement(
                replayButton.gameObject,
                CelebrationCopy.MapCtaPreferredWidth,
                CelebrationCopy.MapCtaFlexibleWidth);
            return;
        }

        // Campaign: Next/Map primary width; Replay secondary until chase bump
        float nextWidth = CelebrationCopy.NextCtaWidthForLabel(nextLabel != null ? nextLabel.text : null);
        CelebrationCopy.ApplyCtaLayoutElement(nextButton.gameObject, nextWidth, CelebrationCopy.NextCtaFlexibleWidth);
        CelebrationCopy.ApplyCtaLayoutElement(replayButton.gameObject, CelebrationCopy.ReplayCtaPreferredWidth, CelebrationCopy.ReplayCtaFlexibleWidth);
    }

    /// <summary>
    /// Soft primary/secondary weight via label color only — no scale/VFX (juice owns pops).
    /// Under-perfect: Replay is chase invite; daily chase promotes CHASE DAILY over TO THE MAP;
    /// saga leftover promotes CHASE ON MAP.
    /// </summary>
    private void ApplyCtaEmphasis(bool inviteStarChase, bool finaleChaseMap = false, bool dailyChasePrimary = false)
    {
        if (nextLabel != null)
            nextLabel.color = CelebrationCopy.ContinueCtaColor(finaleChaseMap, dailyChasePrimary);
        if (replayLabel != null)
            replayLabel.color = CelebrationCopy.ReplayCtaColor(inviteStarChase, dailyChasePrimary, finaleChaseMap);

        // Chase invitation: slight preferred-width bump so CHASE STARS / CHASE DAILY read as real choices.
        // Daily chase already sized as primary; finale map chase keeps replay compact under CHASE ON MAP.
        if (replayButton != null && !dailyChasePrimary && !finaleChaseMap)
        {
            float chaseWidth = CelebrationCopy.ReplayCtaWidth(inviteStarChase);
            CelebrationCopy.ApplyCtaLayoutElement(replayButton.gameObject, chaseWidth, CelebrationCopy.ReplayCtaFlexibleWidth);
        }
        if (finaleChaseMap && nextButton != null)
            CelebrationCopy.ApplyCtaLayoutElement(nextButton.gameObject, CelebrationCopy.NextCtaChaseWidth, CelebrationCopy.NextCtaFlexibleWidth);
    }

    /// <summary>
    /// Let star ignition read before the continue CTA accepts input (flow only).
    /// </summary>
    private void GateContinueUntilStarsSettle(int stars)
    {
        if (nextButton == null) return;
        Button btn = nextButton.GetComponent<Button>();
        if (btn == null) return;

        VictoryStarIgnition ignition = GetComponentInChildren<VictoryStarIgnition>(true);
        float delay = CelebrationCopy.ContinueGateFallbackSeconds;
        if (ignition != null)
            delay = CelebrationCopy.ContinueGateDelayFromIgnition(
                ignition.initialDelay, ignition.delayBetweenStars, ignition.popDuration, stars);

        EnsureContinueReady();
        continueGateRoutine = StartCoroutine(EnableContinueAfterDelay(btn, delay));
    }

    private IEnumerator EnableContinueAfterDelay(Button btn, float delay)
    {
        btn.interactable = false;
        // Replay / CHASE STARS / CHASE DAILY stays available during the continue gate
        if (replayButton != null)
        {
            Button replayBtn = replayButton.GetComponent<Button>();
            if (replayBtn != null) replayBtn.interactable = true;
        }
        Color labelColor = nextLabel != null ? nextLabel.color : Color.white;
        CelebrationCopy.SetLabelAlpha(nextLabel, CelebrationCopy.GateDimAlpha);

        // Scaled WaitForSeconds — matches VictoryStarIgnition timing (same timeScale)
        yield return new WaitForSeconds(delay);

        if (btn != null) btn.interactable = true;
        if (nextLabel != null) nextLabel.color = labelColor;
        continueGateRoutine = null;
    }

    /// <summary>
    /// Invoked when the Next button should respect OpenMap vs NextLevel.
    /// SolitaireManager.NextLevel routes through ResolveContinue.
    /// </summary>
    public bool TryResolveContinue(SolitaireManager manager)
    {
        if (continueMode == ContinueMode.OpenMap)
        {
            OpenSagaMap(manager);
            return true;
        }
        return false;
    }

    /// <summary>Stop/clear win particles on celebration egress (fence: Play stays with Present).</summary>
    public static void StopWinParticles(SolitaireManager manager)
    {
        if (manager != null && manager.winParticles != null)
            manager.winParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public static void OpenSagaMap(SolitaireManager manager)
    {
        if (manager != null && manager.victoryPanel != null)
            manager.victoryPanel.SetActive(false);
        if (manager != null && manager.gameOverPanel != null)
            manager.gameOverPanel.SetActive(false);
        StopWinParticles(manager);

        MainMenuManager menu = Object.FindAnyObjectByType<MainMenuManager>(FindObjectsInactive.Include);
        if (menu != null)
        {
            // Clear overlay menus so the saga map is the only surface
            menu.CloseMenu();
            menu.CloseSettings();
            menu.CloseCredits();
            menu.CloseShop();
            HideNamedPanel(CelebrationCopy.JournalPanelName);
            menu.OpenLevelSelect();
            return;
        }

        // Fallback: hide board panels if menu wiring is missing
        HideNamedPanel(CelebrationCopy.JournalPanelName);
        GameObject levelSelect = GameObject.Find(CelebrationCopy.LevelSelectPanelName);
        if (levelSelect != null) levelSelect.SetActive(true);
    }

    private static void HideNamedPanel(string panelName)
    {
        if (string.IsNullOrEmpty(panelName)) return;
        // Include inactive: journal may sit under a disabled canvas branch after board hide
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || t.name != panelName) continue;
            if (!t.gameObject.scene.IsValid()) continue;
            t.gameObject.SetActive(false);
            return;
        }
    }

    private static bool HasNextCampaignLevel(SolitaireManager manager)
    {
        if (manager?.levelManager == null) return false;
        int idx = manager.levelManager.currentLevelIndex;
        if (idx < 0) return false;
        return manager.levelManager.levels != null && (idx + 1) < manager.levelManager.levels.Count;
    }

    private static bool IsBossNode(SolitaireManager manager)
    {
        if (manager?.levelManager == null) return false;
        return CelebrationCopy.IsBossIndex(manager.levelManager.currentLevelIndex);
    }

    private static string ShortLevelName(SolitaireManager manager, int index)
    {
        if (manager?.levelManager?.levels == null) return null;
        if (index < 0 || index >= manager.levelManager.levels.Count) return null;
        LevelData data = manager.levelManager.levels[index];
        if (data == null) return null;
        return CelebrationCopy.ShortLevelTitle(data.levelName);
    }

    public static void AttachAndPresent(GameObject panel, SolitaireManager manager, int stars, int coinsEarned, int previousBestStars = 0)
    {
        if (panel == null) return;
        // Present activates the panel before ignition/gates (coroutines need an active GO)
        VictoryPanelController ctrl = panel.GetComponent<VictoryPanelController>();
        if (ctrl == null) ctrl = panel.AddComponent<VictoryPanelController>();
        ctrl.Present(manager, stars, coinsEarned, previousBestStars);
    }
}
