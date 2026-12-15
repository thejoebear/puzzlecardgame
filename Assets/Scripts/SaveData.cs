using System.Collections.Generic;

[System.Serializable]
public class LevelProgress
{
    public int levelIndex;
    public int stars;
    public bool isUnlocked;
}

[System.Serializable]
public class SaveData
{
    public int lastUnlockedLevelIndex = 0;
    public List<LevelProgress> levelProgressList = new List<LevelProgress>();
    public List<string> discoveredFactIds = new List<string>();
    public List<string> seenTipIds = new List<string>();

    // Starter coins: one cheap ability (Sight) or one Pull before the first win.
    public int astralCoins = AbilityEconomy.StarterCoins;
    /// <summary>Campaign clears only (not Daily/Void). Drives first-session bonuses.</summary>
    public int campaignWins = 0;
    public float musicVolume = 0.75f;
    public float sfxVolume = 0.75f;

    // Daily Challenge retention hooks (calendar streak, Void clears).
    public int dailyStreak;
    public int bestDailyStreak;
    public int lastDailyClearYmd; // yyyyMMdd, 0 = never
    public int voidClears;

    // Accessibility mirror (PlayerPrefs remain source of truth for juice compatibility).
    public bool reducedMotion;
    public bool highContrast;
    public bool hapticsEnabled = true;
    public float textScale = 1f;
}
