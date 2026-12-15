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
        if (title == null)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "VictoryText") { title = t; break; }
            }
        }
        if (title != null) titleText = title.GetComponent<TextMeshProUGUI>();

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
                rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 560f), Mathf.Max(rt.sizeDelta.y, 110f));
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

        bool isDaily = manager != null && manager.levelManager != null && manager.levelManager.currentLevelIndex < 0;
        bool isBoss = IsBossNode(manager);
        bool hasNext = HasNextCampaignLevel(manager);

        ApplyHeadline(stars, isDaily, isBoss, hasNext);
        ApplyStarSummary(stars, coinsEarned, manager, previousBestStars, hasNext);
        ApplyContinueCta(manager, isDaily, hasNext, stars);
        ApplyReplayLabel(isDaily, stars, previousBestStars);
        PromoteContinueButton();
        ApplyCtaEmphasis(stars < 3 && !isDaily);
    }

    private void ApplyHeadline(int stars, bool isDaily, bool isBoss, bool hasNext)
    {
        if (titleText == null) return;

        if (isDaily)
        {
            titleText.text = stars >= 3 ? "DAILY PERFECT" : (stars == 2 ? "DAILY CLEARED" : "DAILY SURVIVED");
            return;
        }

        if (isBoss)
        {
            titleText.text = stars >= 3 ? "APEX ALIGNED" : (stars == 2 ? "APEX CLEARED" : "APEX SURVIVED");
            return;
        }

        if (!hasNext)
        {
            titleText.text = stars >= 3 ? "SAGA MASTERED" : "SAGA COMPLETE";
            return;
        }

        titleText.text = stars >= 3
            ? "PERFECT ALIGNMENT"
            : (stars == 2 ? "CONSTELLATION CLEARED" : "VOYAGE COMPLETE");
    }

    private void ApplyStarSummary(int stars, int coinsEarned, SolitaireManager manager, int previousBestStars, bool hasNext)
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

        string bestLine = BuildBestLine(stars, previousBestStars);
        string thresholdHint = BuildThresholdHint(stars, manager);
        string unlockLine = null;
        if (hasNext && previousBestStars <= 0)
            unlockLine = "New voyage unlocked on the map";

        var lines = new System.Collections.Generic.List<string>
        {
            $"{glyphs}  {grade}  ·  +{coinsEarned} coins"
        };
        if (!string.IsNullOrEmpty(bestLine)) lines.Add(bestLine);
        if (!string.IsNullOrEmpty(unlockLine)) lines.Add(unlockLine);
        if (!string.IsNullOrEmpty(thresholdHint)) lines.Add(thresholdHint);
        starRatingText.text = string.Join("\n", lines);
    }

    private static string BuildBestLine(int stars, int previousBestStars)
    {
        if (previousBestStars <= 0 && stars > 0)
            return "First clear on this node";
        if (stars > previousBestStars)
            return $"New best — was {StarGlyphs(previousBestStars)}";
        if (stars == previousBestStars && stars > 0)
            return stars >= 3 ? "Matched your best" : "Matched your best — room to climb";
        if (stars < previousBestStars)
            return $"Best remains {StarGlyphs(previousBestStars)} — chase it";
        return null;
    }

    private static string StarGlyphs(int stars)
    {
        stars = Mathf.Clamp(stars, 0, 3);
        return new string('★', stars) + new string('☆', 3 - stars);
    }

    private static string BuildThresholdHint(int stars, SolitaireManager manager)
    {
        if (manager == null || manager.activeLevel == null) return null;
        int moves = manager.moveCount;
        LevelData level = manager.activeLevel;

        if (stars >= 3)
            return $"Moves {moves}  ·  locked 3★ (≤{level.threeStarMoves})";

        if (stars == 2)
        {
            int shave = moves - level.threeStarMoves;
            if (shave <= 0)
                return $"Moves {moves}  ·  2★ band";
            if (shave == 1)
                return $"Moves {moves}  ·  shave 1 move for ★★★";
            return $"Moves {moves}  ·  shave {shave} moves for ★★★ (≤{level.threeStarMoves})";
        }

        int shaveTwo = moves - level.twoStarMoves;
        if (shaveTwo <= 0)
            return $"Moves {moves}  ·  on the edge of 2★ (≤{level.twoStarMoves})";
        if (shaveTwo == 1)
            return $"Moves {moves}  ·  shave 1 move for ★★☆";
        return $"Moves {moves}  ·  shave {shaveTwo} moves for ★★☆ (≤{level.twoStarMoves})";
    }

    private void ApplyContinueCta(SolitaireManager manager, bool isDaily, bool hasNext, int stars)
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
                int nextIdx = manager.levelManager.currentLevelIndex + 1;
                // Crossing a constellation page boundary after a boss
                if (IsBossNode(manager))
                {
                    nextLabel.text = "NEXT CONSTELLATION";
                }
                else
                {
                    string nextName = ShortLevelName(manager, nextIdx);
                    if (string.IsNullOrEmpty(nextName))
                        nextLabel.text = "NEXT VOYAGE";
                    else if (stars >= 3)
                        nextLabel.text = $"ONWARD: {nextName}";
                    else
                        nextLabel.text = $"NEXT: {nextName}";
                }
            }
            return;
        }

        // Final campaign node — send player back to the saga map
        continueMode = ContinueMode.OpenMap;
        nextButton.gameObject.SetActive(true);
        if (nextLabel != null) nextLabel.text = "RETURN TO MAP";
    }

    private void ApplyReplayLabel(bool isDaily, int stars, int previousBestStars)
    {
        if (replayLabel == null) return;
        if (isDaily)
            replayLabel.text = "REPLAY DAILY";
        else if (stars < 3 || stars < previousBestStars)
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

    public static void AttachAndPresent(GameObject panel, SolitaireManager manager, int stars, int coinsEarned, int previousBestStars = 0)
    {
        if (panel == null) return;
        VictoryPanelController ctrl = panel.GetComponent<VictoryPanelController>();
        if (ctrl == null) ctrl = panel.AddComponent<VictoryPanelController>();
        ctrl.Present(manager, stars, coinsEarned, previousBestStars);
    }
}
