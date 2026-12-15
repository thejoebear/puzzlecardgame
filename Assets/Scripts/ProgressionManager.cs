using UnityEngine;
using System.Linq;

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
        currentSave.campaignWins = 0;
        SaveProgress();
        ShipLog.Info("<color=orange>Progress reset.</color>");
    }
}
