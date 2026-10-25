using UnityEngine;
using System.Collections.Generic;
using System;

public class DailyChallengeManager : MonoBehaviour
{
    public static DailyChallengeManager Instance;

    public LevelData dailyLevelTemplate;
    public List<FactPack> allFactPacks;
    public List<VisualTheme> themes;

    void Awake()
    {
        Instance = this;
    }

    public LevelData GenerateDailyLevel()
    {
        int daySeed = DateTime.Today.Year * 10000 + DateTime.Today.Month * 100 + DateTime.Today.Day;
        // Map into mid/late campaign curve (skip tutorial band 0-19)
        int dailyIndex = (Mathf.Abs(daySeed) % 480) + 20;
        var rng = new System.Random(daySeed ^ 0x5F3759DF);

        var inputs = new CampaignLevelGenerator.GeneratorInputs
        {
            factPacks = allFactPacks != null ? allFactPacks.ToArray() : null,
            themes = themes != null && themes.Count > 0
                ? themes.ToArray()
                : (dailyLevelTemplate != null && dailyLevelTemplate.theme != null
                    ? new[] { dailyLevelTemplate.theme }
                    : null)
        };

        LevelData level = CampaignLevelGenerator.BuildDaily(dailyIndex, inputs, rng);
        return level;
    }
}
