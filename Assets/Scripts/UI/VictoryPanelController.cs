using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Win celebration UX: headline / star summary / next-level CTA copy and flow.
/// Text and button hierarchy only — juice VFX lives on FeelFeedback / VictoryPanelJuice.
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

    void Awake()
    {
        Cache();
    }

    void OnDisable()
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
        // Restore undimmed primary color if gate was interrupted mid-fade
        if (nextLabel != null)
        {
            Color c = nextLabel.color;
            c.a = 1f;
            nextLabel.color = c;
        }
    }

    private void Cache()
    {
        Transform title = transform.Find("VictoryText");
        if (title == null)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "VictoryText") { title = t; break; }
            }
        }
        if (title != null)
        {
            titleText = title.GetComponent<TextMeshProUGUI>();
            RectTransform titleRt = title as RectTransform;
            if (titleRt != null)
                titleRt.sizeDelta = new Vector2(Mathf.Max(titleRt.sizeDelta.x, 640f), Mathf.Max(titleRt.sizeDelta.y, 70f));
            if (titleText != null)
            {
                titleText.enableAutoSizing = true;
                titleText.fontSizeMin = 28f;
                titleText.fontSizeMax = Mathf.Max(titleText.fontSizeMax, 60f);
                titleText.alignment = TextAlignmentOptions.Center;
            }
        }

        Transform stars = transform.Find("StarRatingText");
        if (stars == null)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "StarRatingText") { stars = t; break; }
            }
        }
        if (stars != null)
        {
            // Prefab may ship inactive; celebration copy needs it visible
            stars.gameObject.SetActive(true);
            starRatingText = stars.GetComponent<TextMeshProUGUI>();
            RectTransform rt = stars as RectTransform;
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 560f), Mathf.Max(rt.sizeDelta.y, 130f));
                // Sit just under the title / above buttons without fighting aura art
                if (Mathf.Approximately(rt.anchoredPosition.x, 0f) && Mathf.Abs(rt.anchoredPosition.y) < 1f)
                    rt.anchoredPosition = new Vector2(0f, -56f);
            }
            if (starRatingText != null)
            {
                starRatingText.enableAutoSizing = true;
                starRatingText.fontSizeMin = 18f;
                starRatingText.fontSizeMax = 32f;
                starRatingText.enableWordWrapping = true;
                starRatingText.alignment = TextAlignmentOptions.Center;
            }
        }

        nextButton = transform.Find("NextLevelButton");
        if (nextButton == null) nextButton = transform.Find("ButtonContainer/NextLevelButton");
        if (nextButton == null)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "NextLevelButton") { nextButton = t; break; }
            }
        }
        if (nextButton != null) nextLabel = nextButton.GetComponentInChildren<TextMeshProUGUI>(true);

        replayButton = transform.Find("PlayAgainButton");
        if (replayButton == null) replayButton = transform.Find("ButtonContainer/PlayAgainButton");
        if (replayButton == null)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "PlayAgainButton") { replayButton = t; break; }
            }
        }
        if (replayButton != null) replayLabel = replayButton.GetComponentInChildren<TextMeshProUGUI>(true);
    }

    public void Present(SolitaireManager manager, int stars, int coinsEarned, int previousBestStars = 0)
    {
        if (titleText == null) Cache();
        gameObject.SetActive(true);

        bool isDaily = manager != null && manager.levelManager != null && manager.levelManager.currentLevelIndex < 0;
        bool isBoss = IsBossNode(manager);
        bool hasNext = HasNextCampaignLevel(manager);

        ApplyMoveReadout(manager);
        ApplyCoinReadout(coinsEarned);
        ApplyStarIgnition(stars);

        ApplyHeadline(stars, isDaily, isBoss, hasNext);
        ApplyStarSummary(stars, coinsEarned, manager, previousBestStars, hasNext);
        ApplyContinueCta(manager, isDaily, hasNext, stars);
        ApplyReplayLabel(isDaily, stars, previousBestStars);
        PromoteContinueButton();
        ApplyCtaEmphasis(stars < 3 && !isDaily);
        GateContinueUntilStarsSettle(stars);
    }

    private void ApplyMoveReadout(SolitaireManager manager)
    {
        string moveFormat = "MOVES: {0}";
        if (manager?.activeLevel != null)
            moveFormat = CelebrationCopy.MoveFormat(manager.activeLevel.threeStarMoves, manager.activeLevel.twoStarMoves);

        MoveCountRoller roller = GetComponentInChildren<MoveCountRoller>(true);
        TextMeshProUGUI moveText = transform.Find("MoveCountText")?.GetComponent<TextMeshProUGUI>();
        if (moveText == null)
        {
            foreach (var tmp in GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp != null && tmp.gameObject.name == "MoveCountText") { moveText = tmp; break; }
            }
        }
        if (moveText != null)
        {
            RectTransform moveRt = moveText.transform as RectTransform;
            if (moveRt != null)
                moveRt.sizeDelta = new Vector2(Mathf.Max(moveRt.sizeDelta.x, 560f), Mathf.Max(moveRt.sizeDelta.y, 40f));
            moveText.enableAutoSizing = true;
            moveText.fontSizeMin = 16f;
            moveText.fontSizeMax = 35f;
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
        Transform coinGroup = transform.Find("CoinsEarnedText");
        if (coinGroup == null) return;
        TextMeshProUGUI coinText = coinGroup.GetComponentInChildren<TextMeshProUGUI>();
        if (coinText != null) coinText.text = CelebrationCopy.CoinsLine(coinsEarned);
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
    }

    private void ApplyStarSummary(int stars, int coinsEarned, SolitaireManager manager, int previousBestStars, bool hasNext)
    {
        if (starRatingText == null) return;

        bool isDaily = manager != null && manager.levelManager != null && manager.levelManager.currentLevelIndex < 0;
        string bestLine = CelebrationCopy.BestLine(stars, previousBestStars);
        string thresholdHint = BuildThresholdHint(stars, manager);
        bool isBoss = IsBossNode(manager);
        string unlockLine = CelebrationCopy.UnlockLine(hasNext, previousBestStars);
        string dailyLine = isDaily ? CelebrationCopy.DailyStampLine(stars) : null;
        string finaleLine = CelebrationCopy.FinaleLine(hasNext, isDaily);
        string bossLine = CelebrationCopy.BossClearLine(isBoss, stars);

        // Cap density: grade + up to 3 context lines.
        // Prefer actionable chase tip (threshold) over flavor when space is tight.
        var lines = new System.Collections.Generic.List<string>
        {
            $"{CelebrationCopy.StarGlyphs(stars)}  {CelebrationCopy.StarGrade(stars)}  ·  {CelebrationCopy.CoinsLine(coinsEarned)}"
        };
        void AddCapped(string line)
        {
            if (string.IsNullOrEmpty(line) || lines.Count >= 4) return;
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
        if (hasNext && manager?.levelManager != null)
            nextName = ShortLevelName(manager, manager.levelManager.currentLevelIndex + 1);

        int levelIndex = manager?.levelManager != null ? manager.levelManager.currentLevelIndex : 0;
        nextLabel.text = CelebrationCopy.ContinueLabel(isDaily, isBoss, hasNext, stars, nextName, levelIndex);
    }

    private void ApplyReplayLabel(bool isDaily, int stars, int previousBestStars)
    {
        if (replayLabel == null) return;
        replayLabel.text = CelebrationCopy.ReplayLabel(isDaily, stars, previousBestStars);
    }

    private void PromoteContinueButton()
    {
        if (nextButton == null || replayButton == null) return;
        // Keep Next as the rightmost / trailing sibling so it reads as the primary CTA
        nextButton.SetAsLastSibling();

        // Prefer a wider Next slot in the horizontal button row (layout only — no juice pops)
        LayoutElement nextLe = nextButton.GetComponent<LayoutElement>();
        if (nextLe == null) nextLe = nextButton.gameObject.AddComponent<LayoutElement>();
        nextLe.preferredWidth = Mathf.Max(nextLe.preferredWidth, 220f);
        nextLe.flexibleWidth = 1.15f;

        LayoutElement replayLe = replayButton.GetComponent<LayoutElement>();
        if (replayLe == null) replayLe = replayButton.gameObject.AddComponent<LayoutElement>();
        replayLe.preferredWidth = Mathf.Max(replayLe.preferredWidth, 160f);
        replayLe.flexibleWidth = 1f;
    }

    /// <summary>
    /// Soft primary/secondary weight via label color only — no scale/VFX (juice owns pops).
    /// When under 3★, keep Next primary but tint Replay as the star-chase invitation.
    /// </summary>
    private void ApplyCtaEmphasis(bool inviteStarChase)
    {
        Color primary = new Color(1f, 0.95f, 0.75f, 1f);
        Color secondary = new Color(0.78f, 0.82f, 0.9f, 0.92f);
        Color chase = new Color(1f, 0.88f, 0.55f, 1f);

        if (nextLabel != null)
            nextLabel.color = primary;
        if (replayLabel != null)
            replayLabel.color = inviteStarChase ? chase : secondary;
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
        float delay = 0.35f;
        if (ignition != null)
            delay = ignition.initialDelay + ignition.delayBetweenStars * Mathf.Max(1, stars) + ignition.popDuration * 0.5f;

        if (continueGateRoutine != null)
            StopCoroutine(continueGateRoutine);
        continueGateRoutine = StartCoroutine(EnableContinueAfterDelay(btn, delay));
    }

    private IEnumerator EnableContinueAfterDelay(Button btn, float delay)
    {
        btn.interactable = false;
        Color labelColor = nextLabel != null ? nextLabel.color : Color.white;
        if (nextLabel != null)
        {
            Color dim = labelColor;
            dim.a = 0.45f;
            nextLabel.color = dim;
        }

        yield return new WaitForSeconds(Mathf.Clamp(delay, 0.2f, 2.5f));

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

    public static void OpenSagaMap(SolitaireManager manager)
    {
        if (manager != null && manager.victoryPanel != null)
            manager.victoryPanel.SetActive(false);
        if (manager != null && manager.gameOverPanel != null)
            manager.gameOverPanel.SetActive(false);

        MainMenuManager menu = Object.FindAnyObjectByType<MainMenuManager>(FindObjectsInactive.Include);
        if (menu != null)
        {
            // Clear overlay menus so the saga map is the only surface
            menu.CloseMenu();
            menu.CloseSettings();
            menu.CloseCredits();
            menu.CloseShop();
            menu.OpenLevelSelect();
            return;
        }

        // Fallback: hide board panels if menu wiring is missing
        GameObject levelSelect = GameObject.Find("LevelSelectPanel");
        if (levelSelect != null) levelSelect.SetActive(true);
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
        int idx = manager.levelManager.currentLevelIndex;
        if (idx < 0) return false;
        // Saga map treats every 10th node (page end) as boss
        return ((idx + 1) % 10) == 0;
    }

    private static string ShortLevelName(SolitaireManager manager, int index)
    {
        if (manager?.levelManager?.levels == null) return null;
        if (index < 0 || index >= manager.levelManager.levels.Count) return null;
        LevelData data = manager.levelManager.levels[index];
        if (data == null || string.IsNullOrEmpty(data.levelName)) return null;

        string name = data.levelName;
        int colon = name.IndexOf(':');
        if (colon >= 0 && colon + 1 < name.Length)
            name = name.Substring(colon + 1).Trim();
        else
        {
            int dash = name.IndexOf(" - ");
            if (dash >= 0 && dash + 3 < name.Length)
                name = name.Substring(dash + 3).Trim();
        }

        // "Level 5" / "Star 11" → shorter CTA-friendly labels
        if (name.StartsWith("Level ") && name.Length > 6 && char.IsDigit(name[6]))
            name = "Voyage " + name.Substring(6).Trim();
        else if (name.StartsWith("Star ") && name.Length > 5 && char.IsDigit(name[5]))
            name = name; // already short

        if (name.Length > 22)
            name = name.Substring(0, 20).TrimEnd() + "…";
        return name;
    }

    public static void AttachAndPresent(GameObject panel, SolitaireManager manager, int stars, int coinsEarned, int previousBestStars = 0)
    {
        if (panel == null) return;
        VictoryPanelController ctrl = panel.GetComponent<VictoryPanelController>();
        if (ctrl == null) ctrl = panel.AddComponent<VictoryPanelController>();
        ctrl.Present(manager, stars, coinsEarned, previousBestStars);
    }
}
