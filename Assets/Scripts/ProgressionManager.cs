using UnityEngine;
using System.Linq;

public struct DailyClearResult
{
    public bool firstClearToday;
    public bool isVoid;
    public bool wasComeback; // cleared after a broken streak (gap > 1 day)
    public bool newBestStreak;
    public int streak;
    public int bestStreak;
    public int streakBonusCoins;
    public int voidBonusCoins;
    public int milestoneBonusCoins;
    public int comebackBonusCoins;
    public string summaryLine;
}

public class ProgressionManager : MonoBehaviour
{
    public static ProgressionManager Instance;

    public bool unlockAllLevels = false; // Debug/Cheat flag

    private SaveData currentSave;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            // Never ship with all levels unlocked — scene may still serialize the cheat flag.
            unlockAllLevels = false;
#endif
            LoadProgress();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void UnlockNextLevel(int completedIndex)
    {
        if (completedIndex >= currentSave.lastUnlockedLevelIndex)
        {
            currentSave.lastUnlockedLevelIndex = completedIndex + 1;
            
            // Update the list entry if it exists or add it
            var level = GetOrCreateLevelProgress(completedIndex + 1);
            level.isUnlocked = true;

            SaveProgress();
            ShipLog.Info($"<color=cyan>New Level Unlocked:</color> Level {currentSave.lastUnlockedLevelIndex + 1}");
        }
    }

    public void SaveStars(int levelIndex, int stars)
    {
        var level = GetOrCreateLevelProgress(levelIndex);
        if (stars > level.stars)
        {
            level.stars = stars;
            SaveProgress();
        }
    }

    public int GetStars(int levelIndex)
    {
        var level = currentSave.levelProgressList.FirstOrDefault(l => l.levelIndex == levelIndex);
        return level != null ? level.stars : 0;
    }

    public int GetCoins() => currentSave.astralCoins;

    public int GetCampaignWins() => currentSave != null ? currentSave.campaignWins : 0;

    public void RegisterCampaignWin()
    {
        if (currentSave == null) return;
        currentSave.campaignWins = Mathf.Max(0, currentSave.campaignWins) + 1;
        SaveProgress();
    }

    public void AddCoins(int amount)
    {
        if (amount == 0 || currentSave == null) return;
        currentSave.astralCoins = Mathf.Max(0, currentSave.astralCoins + amount);
        SaveProgress();
        Debug.Log($"<color=yellow>Astral Coins Added:</color> {amount}. Total: {currentSave.astralCoins}");
        FeelFeedback.Ensure()?.CoinsGained(amount, Vector3.zero);
    }

    public bool SpendCoins(int amount)
    {
        if (amount <= 0 || currentSave == null) return false;
        if (currentSave.astralCoins >= amount)
        {
            currentSave.astralCoins -= amount;
            SaveProgress();
            Debug.Log($"<color=orange>Astral Coins Spent:</color> {amount}. Remaining: {currentSave.astralCoins}");
            FeelFeedback.Ensure()?.CoinsSpent(amount, Vector3.zero);
            return true;
        }
        return false;
    }

    private static void NotifyCoinDisplays()
    {
        foreach (var display in Object.FindObjectsByType<CoinDisplayUI>(FindObjectsInactive.Exclude))
            display.Refresh();
        if (AbilitySystem.Instance != null)
            AbilitySystem.Instance.UpdateHUDCoins();
    }

    public bool IsLevelUnlocked(int index)
    {
        if (unlockAllLevels || index == 0) return true;
        var level = currentSave.levelProgressList.FirstOrDefault(l => l.levelIndex == index);
        return level != null ? level.isUnlocked : (index <= currentSave.lastUnlockedLevelIndex);
    }

    public bool HasSeenTip(string tipId)
    {
        if (string.IsNullOrEmpty(tipId) || currentSave == null) return false;
        if (currentSave.seenTipIds == null) currentSave.seenTipIds = new System.Collections.Generic.List<string>();
        return currentSave.seenTipIds.Contains(tipId);
    }

    public void MarkTipSeen(string tipId)
    {
        if (string.IsNullOrEmpty(tipId) || currentSave == null) return;
        if (currentSave.seenTipIds == null) currentSave.seenTipIds = new System.Collections.Generic.List<string>();
        if (currentSave.seenTipIds.Contains(tipId)) return;
        currentSave.seenTipIds.Add(tipId);
        SaveProgress();
    }

    private LevelProgress GetOrCreateLevelProgress(int index)
    {
        var level = currentSave.levelProgressList.FirstOrDefault(l => l.levelIndex == index);
        if (level == null)
        {
            level = new LevelProgress { levelIndex = index, isUnlocked = index <= currentSave.lastUnlockedLevelIndex };
            currentSave.levelProgressList.Add(level);
        }
        return level;
    }

    public void SaveProgress()
    {
        SaveSystem.Save(currentSave);
    }

    private void LoadProgress()
    {
        currentSave = SaveSystem.Load();

        if (currentSave.seenTipIds == null)
            currentSave.seenTipIds = new System.Collections.Generic.List<string>();

        // Initial setup for level 0 if list is empty
        if (currentSave.levelProgressList.Count == 0)
        {
            currentSave.levelProgressList.Add(new LevelProgress { levelIndex = 0, isUnlocked = true });
            // Brand-new save: one ability's worth of coins before the first win
            if (currentSave.astralCoins < AbilityEconomy.StarterCoins)
                currentSave.astralCoins = AbilityEconomy.StarterCoins;
        }
        else
        {
            // Soft rescue for pre-economy saves stuck at 0 coins with no stars yet.
            bool anyStars = false;
            foreach (var level in currentSave.levelProgressList)
            {
                if (level != null && level.stars > 0) { anyStars = true; break; }
            }
            if (!anyStars && currentSave.astralCoins <= 0)
            {
                currentSave.astralCoins = AbilityEconomy.StarterCoins;
                SaveProgress();
            }
        }

        // Migrate older saves that predate campaignWins so first-session bonuses do not re-fire.
        if (currentSave.campaignWins <= 0)
        {
            int starred = 0;
            foreach (var level in currentSave.levelProgressList)
            {
                if (level != null && level.stars > 0) starred++;
            }
            if (starred > 0 || currentSave.lastUnlockedLevelIndex > 0)
            {
                currentSave.campaignWins = Mathf.Max(starred, currentSave.lastUnlockedLevelIndex);
                SaveProgress();
            }
        }
    }

    // Helper for potential future features
    public SaveData GetSaveData() => currentSave;

    /// <summary>
    /// Continue target: first unlocked campaign node with no stars (the frontier),
    /// else the highest unlocked index. Keeps Play→deal on the next dopamine hit.
    /// </summary>
    public int GetContinueLevelIndex()
    {
        if (currentSave == null) return 0;

        int highestUnlocked = Mathf.Max(0, currentSave.lastUnlockedLevelIndex);
        foreach (var level in currentSave.levelProgressList)
        {
            if (level != null && (level.isUnlocked || level.levelIndex <= currentSave.lastUnlockedLevelIndex))
                highestUnlocked = Mathf.Max(highestUnlocked, level.levelIndex);
        }

        for (int i = 0; i <= highestUnlocked; i++)
        {
            if (!IsLevelUnlocked(i)) continue;
            if (GetStars(i) <= 0) return i;
        }

        return highestUnlocked;
    }

    /// <summary>Settings wipe: clears stars, unlocks, tips, coins. Keeps volume prefs.</summary>
    public void ResetAllProgress()
    {
        float music = currentSave != null ? currentSave.musicVolume : 0.75f;
        float sfx = currentSave != null ? currentSave.sfxVolume : 0.75f;
        SaveSystem.ClearSave();
        currentSave = new SaveData
        {
            musicVolume = music,
            sfxVolume = sfx,
            astralCoins = 5,
            seenTipIds = new System.Collections.Generic.List<string>()
        };
        currentSave.levelProgressList.Add(new LevelProgress { levelIndex = 0, isUnlocked = true });
        currentSave.dailyStreak = 0;
        currentSave.bestDailyStreak = 0;
        currentSave.lastDailyClearYmd = 0;
        currentSave.voidClears = 0;
        currentSave.campaignWins = 0;
        SaveProgress();
        ShipLog.Info("<color=orange>Progress reset.</color>");
    }

    public int GetDailyStreak() => currentSave != null ? currentSave.dailyStreak : 0;
    public int GetBestDailyStreak() => currentSave != null ? currentSave.bestDailyStreak : 0;
    public int GetVoidClears() => currentSave != null ? currentSave.voidClears : 0;
    public bool HasClearedDailyToday()
    {
        if (currentSave == null) return false;
        return currentSave.lastDailyClearYmd == DailyChallengeManager.TodayYmd();
    }

    /// <summary>
    /// If the player skipped a day, zero the live streak so menu "at risk" isn't a lie.
    /// Returns true when a previously positive streak was broken this call.
    /// </summary>
    public bool ExpireBrokenDailyStreak()
    {
        if (currentSave == null) return false;
        int today = DailyChallengeManager.TodayYmd();
        int yesterday = YesterdayYmd(today);
        if (currentSave.lastDailyClearYmd == today || currentSave.lastDailyClearYmd == yesterday)
            return false;
        if (currentSave.dailyStreak <= 0)
            return false;

        currentSave.dailyStreak = 0;
        SaveProgress();
        return true;
    }

    /// <summary>
    /// Records a daily win once per calendar day. Pass <paramref name="clearYmd"/> when the
    /// board was generated for a specific date (midnight rollover edge case).
    /// </summary>
    public DailyClearResult RecordDailyClear(bool isVoid, int clearYmd = 0)
    {
        var result = new DailyClearResult { isVoid = isVoid };
        if (currentSave == null) return result;

        int day = clearYmd > 0 ? clearYmd : DailyChallengeManager.TodayYmd();
        if (currentSave.lastDailyClearYmd == day)
        {
            result.firstClearToday = false;
            result.streak = currentSave.dailyStreak;
            result.bestStreak = currentSave.bestDailyStreak;
            result.summaryLine = $"Streak {result.streak} · already claimed for that day";
            return result;
        }

        result.firstClearToday = true;
        int previousDay = YesterdayYmd(day);
        if (currentSave.lastDailyClearYmd == previousDay)
        {
            currentSave.dailyStreak = Mathf.Max(1, currentSave.dailyStreak) + 1;
            result.wasComeback = false;
        }
        else
        {
            result.wasComeback = currentSave.lastDailyClearYmd > 0 && currentSave.lastDailyClearYmd != day;
            currentSave.dailyStreak = 1;
        }

        currentSave.lastDailyClearYmd = day;
        if (currentSave.dailyStreak > currentSave.bestDailyStreak)
        {
            currentSave.bestDailyStreak = currentSave.dailyStreak;
            result.newBestStreak = true;
        }

        if (isVoid)
            currentSave.voidClears++;

        result.streak = currentSave.dailyStreak;
        result.bestStreak = currentSave.bestDailyStreak;

        // +1 coin per streak day, capped at 7.
        result.streakBonusCoins = Mathf.Min(result.streak, 7);
        if (result.streak == 3) result.milestoneBonusCoins = 3;
        else if (result.streak == 7) result.milestoneBonusCoins = 7;
        else if (result.streak > 0 && result.streak % 7 == 0) result.milestoneBonusCoins = 7;

        if (isVoid) result.voidBonusCoins = 5;
        if (result.wasComeback) result.comebackBonusCoins = 2;

        int bonus = result.streakBonusCoins + result.milestoneBonusCoins + result.voidBonusCoins + result.comebackBonusCoins;
        if (bonus > 0) AddCoins(bonus);

        SaveProgress();

        result.summaryLine = BuildDailySummary(result);
        PlayerPrefs.SetInt("DailyArchive_" + day, 1);
        PlayerPrefs.Save();
        return result;
    }

    private static string BuildDailySummary(DailyClearResult r)
    {
        string line;
        if (r.wasComeback && r.isVoid) line = $"Void comeback · streak {r.streak}";
        else if (r.wasComeback) line = $"Comeback · streak {r.streak}";
        else if (r.isVoid && r.streak == 3) line = "Void Triad streak!";
        else if (r.isVoid && r.streak == 7) line = "Void Week streak!";
        else if (r.streak == 3) line = "Triad streak!";
        else if (r.streak == 7) line = "Week streak!";
        else if (r.streak > 0 && r.streak % 7 == 0) line = $"Week×{r.streak / 7} streak!";
        else line = $"Daily streak {r.streak}";

        if (r.newBestStreak) line += " · new best!";
        else if (r.bestStreak > r.streak) line += $" (best {r.bestStreak})";
        // Flavor name is prepended by SolitaireWinState when available; keep a fallback beat.
        if (r.isVoid && !r.wasComeback && r.streak != 3 && r.streak != 7)
            line += " · survived the Void";
        int bonus = r.streakBonusCoins + r.milestoneBonusCoins + r.voidBonusCoins + r.comebackBonusCoins;
        if (r.firstClearToday && bonus > 0) line += $" · +{bonus} coins";
        return line;
    }

    private static int YesterdayYmd(int todayYmd)
    {
        int y = todayYmd / 10000;
        int m = (todayYmd / 100) % 100;
        int d = todayYmd % 100;
        var dt = new System.DateTime(y, m, d).AddDays(-1);
        return dt.Year * 10000 + dt.Month * 100 + dt.Day;
    }
}
