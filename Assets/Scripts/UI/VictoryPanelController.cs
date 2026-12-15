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
        ResetContinueMode();
        boundManager = null;
    }

    private void Cache()
    {
        Transform title = FindDeep("VictoryText");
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

        Transform stars = FindDeep("StarRatingText");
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

        nextButton = FindDeep("NextLevelButton", "ButtonContainer/NextLevelButton");
        if (nextButton != null)
        {
            nextLabel = nextButton.GetComponentInChildren<TextMeshProUGUI>(true);
            PrepareCtaLabel(nextLabel);
        }

        replayButton = FindDeep("PlayAgainButton", "ButtonContainer/PlayAgainButton");
        if (replayButton != null)
        {
            replayLabel = replayButton.GetComponentInChildren<TextMeshProUGUI>(true);
            PrepareCtaLabel(replayLabel);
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

    public void Present(SolitaireManager manager, int stars, int coinsEarned, int previousBestStars = 0)
    {
        if (titleText == null) Cache();
        if (manager != null && manager.gameOverPanel != null)
            manager.gameOverPanel.SetActive(false);
        gameObject.SetActive(true);
        stars = Mathf.Clamp(stars, 0, CelebrationCopy.MaxStars);
        coinsEarned = Mathf.Max(0, coinsEarned);
        previousBestStars = Mathf.Clamp(previousBestStars, 0, CelebrationCopy.MaxStars);

        bool isDaily = manager != null && manager.levelManager != null && manager.levelManager.currentLevelIndex < 0;
        bool isBoss = IsBossNode(manager);
        bool hasNext = HasNextCampaignLevel(manager);

        ApplyMoveReadout(manager);
        ApplyCoinReadout(coinsEarned);
        ApplyStarIgnition(stars);

        ApplyHeadline(stars, isDaily, isBoss, hasNext);
        ApplyStarSummary(stars, coinsEarned, manager, previousBestStars, hasNext);
        boundManager = manager;
        // Clear any prior settle gate before rewiring CTAs (re-Present while still active)
        EnsureContinueReady();
        WireButtons();
        ApplyContinueCta(manager, isDaily, hasNext, stars);
        ApplyReplayLabel(isDaily, stars, previousBestStars);
        bool inviteStarChase = stars < CelebrationCopy.MaxStars;
        bool finaleChaseMap = !hasNext && !isDaily && inviteStarChase;
        bool dailyChasePrimary = isDaily && inviteStarChase;
        PromoteContinueButton(dailyChasePrimary);
        ApplyCtaEmphasis(inviteStarChase, finaleChaseMap, dailyChasePrimary);
        // Daily under-perfect: CHASE DAILY is already primary — don't dim TO THE MAP behind a gate
        if (dailyChasePrimary)
            EnsureContinueReady();
        else
            GateContinueUntilStarsSettle(stars);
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
        if (nextLabel != null)
        {
            Color c = nextLabel.color;
            c.a = 1f;
            nextLabel.color = c;
        }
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
        // SolitaireManager.NextLevel already routes OpenMap via TryResolveContinue
        if (boundManager != null)
            boundManager.NextLevel();
    }

    private void OnReplayClicked()
    {
        if (boundManager != null)
            boundManager.RestartRound();
    }

    private void ApplyMoveReadout(SolitaireManager manager)
    {
        string moveFormat = CelebrationCopy.MoveFormatFallback;
        if (manager?.activeLevel != null)
            moveFormat = CelebrationCopy.MoveFormat(manager.activeLevel.threeStarMoves, manager.activeLevel.twoStarMoves);

        MoveCountRoller roller = GetComponentInChildren<MoveCountRoller>(true);
        TextMeshProUGUI moveText = FindDeep("MoveCountText")?.GetComponent<TextMeshProUGUI>();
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
            roller.RollTo(moves);
        }
        else if (moveText != null)
        {
            moveText.text = string.Format(moveFormat, moves);
        }
    }

    private void ApplyCoinReadout(int coinsEarned)
    {
        Transform coinGroup = FindDeep("CoinsEarnedText");
        if (coinGroup == null) return;
        coinGroup.gameObject.SetActive(coinsEarned > 0);
        if (coinsEarned <= 0) return;
        TextMeshProUGUI coinText = coinGroup.GetComponentInChildren<TextMeshProUGUI>(true);
        if (coinText != null)
        {
            coinText.raycastTarget = false;
            coinText.text = CelebrationCopy.CoinsLine(coinsEarned);
        }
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
        titleText.color = stars >= CelebrationCopy.MaxStars ? CelebrationCopy.CtaPrimaryColor : CelebrationCopy.CtaChaseColor;
    }

    private void ApplyStarSummary(int stars, int coinsEarned, SolitaireManager manager, int previousBestStars, bool hasNext)
    {
        if (starRatingText == null) return;

        bool isDaily = manager != null && manager.levelManager != null && manager.levelManager.currentLevelIndex < 0;
        int levelIndex = manager?.levelManager != null ? manager.levelManager.currentLevelIndex : -1;
        string bestLine = CelebrationCopy.BestLine(stars, previousBestStars, levelIndex);
        string thresholdHint = BuildThresholdHint(stars, manager);
        bool isBoss = IsBossNode(manager);
        // First-clear best beat already signals a new voyage claim; skip UnlockVoyageLine echo
        bool isFirstClear = previousBestStars <= 0 && stars > 0;
        string unlockLine = isFirstClear
            ? null
            : CelebrationCopy.UnlockLine(hasNext, previousBestStars);
        string dailyLine = isDaily ? CelebrationCopy.DailyStampLine(stars) : null;
        string finaleLine = CelebrationCopy.FinaleLine(hasNext, isDaily, stars);
        // Saga-end finale beat owns leftover/perfect copy; skip apex boss line to avoid double chase
        string bossLine = string.IsNullOrEmpty(finaleLine)
            ? CelebrationCopy.BossClearLine(isBoss, stars)
            : null;

        // Cap density: grade + up to 3 context lines.
        // Order: best → threshold → boss → daily → unlock → finale (threshold preferred over flavor).
        // Skip coins in the grade row when CoinsEarnedText owns the award (avoid double coin copy).
        bool coinReadoutOwnsAward = FindDeep("CoinsEarnedText") != null && coinsEarned > 0;
        var lines = new System.Collections.Generic.List<string>
        {
            CelebrationCopy.GradeSummaryLine(stars, coinsEarned, includeCoins: !coinReadoutOwnsAward)
        };
        void AddCapped(string line)
        {
            if (string.IsNullOrEmpty(line) || lines.Count >= CelebrationCopy.SummaryMaxLines) return;
            lines.Add(line);
        }
        AddCapped(bestLine);
        AddCapped(thresholdHint);
        AddCapped(bossLine);
        AddCapped(dailyLine);
        AddCapped(unlockLine);
        AddCapped(finaleLine);
        starRatingText.text = string.Join("\n", lines);
    }

    private static string BuildThresholdHint(int stars, SolitaireManager manager)
    {
        if (manager == null || manager.activeLevel == null) return null;
        LevelData level = manager.activeLevel;
        return CelebrationCopy.ThresholdHint(stars, manager.moveCount, level.threeStarMoves, level.twoStarMoves);
    }

    private void ApplyContinueCta(SolitaireManager manager, bool isDaily, bool hasNext, int stars)
    {
        if (nextButton == null) return;

        bool isBoss = IsBossNode(manager);
        continueMode = (!isDaily && hasNext) ? ContinueMode.NextLevel : ContinueMode.OpenMap;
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
        nextLabel.text = CelebrationCopy.ContinueLabel(isDaily, isBoss, hasNext, stars, nextName, levelIndex, nextIsBoss);
    }

    private void ApplyReplayLabel(bool isDaily, int stars, int previousBestStars)
    {
        if (replayLabel == null) return;
        replayLabel.text = CelebrationCopy.ReplayLabel(isDaily, stars, previousBestStars);
    }

    private void PromoteContinueButton(bool dailyChasePrimary = false)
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
        if (row != null)
        {
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            row.childControlWidth = true;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = Mathf.Max(row.spacing, CelebrationCopy.CtaRowMinSpacing);
        }

        // Prefer a wider Next slot; bump when the label is a long NEXT CONSTELLATION · name
        LayoutElement nextLe = nextButton.GetComponent<LayoutElement>();
        if (nextLe == null) nextLe = nextButton.gameObject.AddComponent<LayoutElement>();
        float nextWidth = CelebrationCopy.NextCtaPreferredWidth;
        if (nextLabel != null && !string.IsNullOrEmpty(nextLabel.text)
            && nextLabel.text.Length > CelebrationCopy.ShortLevelTitleMaxLen)
            nextWidth += CelebrationCopy.ChaseCtaWidthBump;
        nextLe.preferredWidth = Mathf.Max(nextLe.preferredWidth, nextWidth);
        nextLe.minWidth = Mathf.Max(nextLe.minWidth, CelebrationCopy.NextCtaPreferredWidth * CelebrationCopy.CtaMinWidthFactor);
        nextLe.flexibleWidth = CelebrationCopy.NextCtaFlexibleWidth;

        LayoutElement replayLe = replayButton.GetComponent<LayoutElement>();
        if (replayLe == null) replayLe = replayButton.gameObject.AddComponent<LayoutElement>();
        replayLe.preferredWidth = Mathf.Max(replayLe.preferredWidth, CelebrationCopy.ReplayCtaPreferredWidth);
        replayLe.minWidth = Mathf.Max(replayLe.minWidth, CelebrationCopy.ReplayCtaPreferredWidth * CelebrationCopy.CtaMinWidthFactor);
        replayLe.flexibleWidth = CelebrationCopy.ReplayCtaFlexibleWidth;
    }

    /// <summary>
    /// Soft primary/secondary weight via label color only — no scale/VFX (juice owns pops).
    /// Under-perfect: Replay is chase invite; daily chase promotes CHASE DAILY over TO THE MAP;
    /// saga leftover promotes CHASE ON MAP.
    /// </summary>
    private void ApplyCtaEmphasis(bool inviteStarChase, bool finaleChaseMap = false, bool dailyChasePrimary = false)
    {
        if (nextLabel != null)
        {
            if (finaleChaseMap)
                nextLabel.color = CelebrationCopy.CtaChaseColor;
            else if (dailyChasePrimary)
                nextLabel.color = CelebrationCopy.CtaSecondaryColor;
            else
                nextLabel.color = CelebrationCopy.CtaPrimaryColor;
        }
        if (replayLabel != null)
        {
            if (dailyChasePrimary)
                replayLabel.color = CelebrationCopy.CtaChaseColor;
            else
                replayLabel.color = inviteStarChase ? CelebrationCopy.CtaChaseColor : CelebrationCopy.CtaSecondaryColor;
        }

        // Chase invitation: slight preferred-width bump so CHASE STARS / CHASE ON MAP / CHASE DAILY read as real choices
        if (replayButton != null)
        {
            LayoutElement replayLe = replayButton.GetComponent<LayoutElement>();
            if (replayLe != null)
            {
                float chaseWidth = CelebrationCopy.ReplayCtaPreferredWidth
                    + ((inviteStarChase || dailyChasePrimary) ? CelebrationCopy.ChaseCtaWidthBump : 0f);
                replayLe.preferredWidth = Mathf.Max(replayLe.preferredWidth, chaseWidth);
            }
        }
        if (finaleChaseMap && nextButton != null)
        {
            LayoutElement nextLe = nextButton.GetComponent<LayoutElement>();
            if (nextLe != null)
            {
                float chaseWidth = CelebrationCopy.NextCtaPreferredWidth + CelebrationCopy.ChaseCtaWidthBump;
                nextLe.preferredWidth = Mathf.Max(nextLe.preferredWidth, chaseWidth);
            }
        }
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
            delay = ignition.initialDelay + ignition.delayBetweenStars * Mathf.Max(1, stars) + ignition.popDuration * CelebrationCopy.IgnitionPopSettleFactor;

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
        if (nextLabel != null)
        {
            Color dim = labelColor;
            dim.a = CelebrationCopy.GateDimAlpha;
            nextLabel.color = dim;
        }

        yield return new WaitForSeconds(Mathf.Clamp(delay, CelebrationCopy.ContinueGateMinSeconds, CelebrationCopy.ContinueGateMaxSeconds));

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
            HideNamedPanel("JournalPanel");
            menu.OpenLevelSelect();
            return;
        }

        // Fallback: hide board panels if menu wiring is missing
        HideNamedPanel("JournalPanel");
        GameObject levelSelect = GameObject.Find("LevelSelectPanel");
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
