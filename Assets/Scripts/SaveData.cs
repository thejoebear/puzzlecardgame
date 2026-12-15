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

    // Starter coins: one ability available before the first win (5★ cost).
    public int astralCoins = 5;
    public float musicVolume = 0.75f;
    public float sfxVolume = 0.75f;

    // Daily Challenge retention hooks (calendar streak, Void clears).
    public int dailyStreak;
    public int bestDailyStreak;
    public int lastDailyClearYmd; // yyyyMMdd, 0 = never
    public int voidClears;
}
