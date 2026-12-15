using UnityEngine;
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

    void Awake()
    {
        Cache();
    }

    private void Cache()
    {
        Transform title = transform.Find("VictoryText");
        if (title != null) titleText = title.GetComponent<TextMeshProUGUI>();

        Transform stars = transform.Find("StarRatingText");
        if (stars != null)
        {
            // Prefab ships inactive; celebration copy needs it visible
            stars.gameObject.SetActive(true);
            starRatingText = stars.GetComponent<TextMeshProUGUI>();
            RectTransform rt = stars as RectTransform;
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 520f), Mathf.Max(rt.sizeDelta.y, 72f));
                // Sit just under the title / above buttons without fighting aura art
                if (rt.anchoredPosition == Vector2.zero)
                    rt.anchoredPosition = new Vector2(0f, -48f);
            }
            if (starRatingText != null)
            {
                starRatingText.enableAutoSizing = true;
                starRatingText.fontSizeMin = 18f;
                starRatingText.fontSizeMax = 36f;
                starRatingText.alignment = TextAlignmentOptions.Center;
            }
        }

        nextButton = transform.Find("NextLevelButton");
        if (nextButton == null) nextButton = transform.Find("ButtonContainer/NextLevelButton");
        if (nextButton != null) nextLabel = nextButton.GetComponentInChildren<TextMeshProUGUI>(true);

        replayButton = transform.Find("PlayAgainButton");
        if (replayButton == null) replayButton = transform.Find("ButtonContainer/PlayAgainButton");
        if (replayButton != null) replayLabel = replayButton.GetComponentInChildren<TextMeshProUGUI>(true);
    }

    public void Present(SolitaireManager manager, int stars, int coinsEarned)
    {
        if (titleText == null) Cache();

        bool isDaily = manager != null && manager.levelManager != null && manager.levelManager.currentLevelIndex < 0;
        bool isBoss = IsBossNode(manager);
        bool hasNext = HasNextCampaignLevel(manager);

        ApplyHeadline(stars, isDaily, isBoss, hasNext);
        ApplyStarSummary(stars, coinsEarned, manager);
        ApplyContinueCta(manager, isDaily, hasNext);
        ApplyReplayLabel(isDaily, stars);
        PromoteContinueButton();
    }

    private void ApplyHeadline(int stars, bool isDaily, bool isBoss, bool hasNext)
    {
        if (titleText == null) return;

        if (isDaily)
        {
            titleText.text = stars >= 3 ? "DAILY PERFECT" : "DAILY CLEARED";
            return;
        }

        if (isBoss)
        {
            titleText.text = stars >= 3 ? "APEX ALIGNED" : "APEX CLEARED";
            return;
        }

        if (!hasNext)
        {
            titleText.text = "SAGA COMPLETE";
            return;
        }

        titleText.text = stars >= 3
            ? "PERFECT ALIGNMENT"
            : (stars == 2 ? "CONSTELLATION CLEARED" : "VOYAGE COMPLETE");
    }

    private void ApplyStarSummary(int stars, int coinsEarned, SolitaireManager manager)
    {
        if (starRatingText == null) return;

        string glyphs = stars switch
        {
            3 => "★★★",
            2 => "★★☆",
            1 => "★☆☆",
            _ => "☆☆☆"
        };

        string grade = stars switch
        {
            3 => "Perfect clear",
            2 => "Strong clear",
            1 => "Cleared",
            _ => "Complete"
        };

        string thresholdHint = BuildThresholdHint(stars, manager);
        if (!string.IsNullOrEmpty(thresholdHint))
            starRatingText.text = $"{glyphs}  {grade}  ·  +{coinsEarned} coins\n{thresholdHint}";
        else
            starRatingText.text = $"{glyphs}  {grade}  ·  +{coinsEarned} coins";
    }

    private static string BuildThresholdHint(int stars, SolitaireManager manager)
    {
        if (manager == null || manager.activeLevel == null) return null;
        int moves = manager.moveCount;
        LevelData level = manager.activeLevel;

        if (stars >= 3)
            return $"Moves {moves}  ·  3★ at {level.threeStarMoves} or fewer";

        if (stars == 2)
        {
            int over = moves - level.threeStarMoves;
            if (over > 0)
                return $"Moves {moves}  ·  {over} over 3★ ({level.threeStarMoves})";
            return $"Moves {moves}  ·  2★ band";
        }

        int overTwo = moves - level.twoStarMoves;
        if (overTwo > 0)
            return $"Moves {moves}  ·  {overTwo} over 2★ ({level.twoStarMoves}) — chase a tighter clear";
        return $"Moves {moves}";
    }

    private void ApplyContinueCta(SolitaireManager manager, bool isDaily, bool hasNext)
    {
        if (nextButton == null) return;

        if (isDaily)
        {
            continueMode = ContinueMode.OpenMap;
            nextButton.gameObject.SetActive(true);
            if (nextLabel != null) nextLabel.text = "TO THE MAP";
            return;
        }

        if (hasNext)
        {
            continueMode = ContinueMode.NextLevel;
            nextButton.gameObject.SetActive(true);
            if (nextLabel != null)
            {
                string nextName = ShortLevelName(manager, manager.levelManager.currentLevelIndex + 1);
                nextLabel.text = string.IsNullOrEmpty(nextName)
                    ? "NEXT VOYAGE"
                    : $"NEXT: {nextName}";
            }
            return;
        }

        // Final campaign node — send player back to the saga map
        continueMode = ContinueMode.OpenMap;
        nextButton.gameObject.SetActive(true);
        if (nextLabel != null) nextLabel.text = "RETURN TO MAP";
    }

    private void ApplyReplayLabel(bool isDaily, int stars)
    {
        if (replayLabel == null) return;
        if (isDaily)
            replayLabel.text = "REPLAY DAILY";
        else if (stars < 3)
            replayLabel.text = "CHASE STARS";
        else
            replayLabel.text = "REPLAY";
    }

    private void PromoteContinueButton()
    {
        if (nextButton == null || replayButton == null) return;
        // Keep Next as the rightmost / trailing sibling so it reads as the primary CTA
        nextButton.SetAsLastSibling();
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
        if (name.Length > 22)
            name = name.Substring(0, 20).TrimEnd() + "…";
        return name;
    }

    public static void AttachAndPresent(GameObject panel, SolitaireManager manager, int stars, int coinsEarned)
    {
        if (panel == null) return;
        VictoryPanelController ctrl = panel.GetComponent<VictoryPanelController>();
        if (ctrl == null) ctrl = panel.AddComponent<VictoryPanelController>();
        ctrl.Present(manager, stars, coinsEarned);
    }
}
