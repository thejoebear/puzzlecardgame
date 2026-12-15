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

    public void AddCoins(int amount)
    {
        if (amount == 0 || currentSave == null) return;
        currentSave.astralCoins = Mathf.Max(0, currentSave.astralCoins + amount);
        SaveProgress();
        NotifyCoinDisplays();
        ShipLog.Info($"<color=yellow>Astral Coins Added:</color> {amount}. Total: {currentSave.astralCoins}");
    }

    public bool SpendCoins(int amount)
    {
        if (amount <= 0 || currentSave == null) return false;
        if (currentSave.astralCoins >= amount)
        {
            currentSave.astralCoins -= amount;
            SaveProgress();
            NotifyCoinDisplays();
            ShipLog.Info($"<color=orange>Astral Coins Spent:</color> {amount}. Remaining: {currentSave.astralCoins}");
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
    }

    // Helper for potential future features
    public SaveData GetSaveData() => currentSave;

    /// <summary>Highest unlocked campaign index (for Continue).</summary>
    public int GetContinueLevelIndex()
    {
        int best = 0;
        if (currentSave == null) return 0;
        best = Mathf.Max(0, currentSave.lastUnlockedLevelIndex);
        foreach (var level in currentSave.levelProgressList)
        {
            if (level != null && level.isUnlocked)
                best = Mathf.Max(best, level.levelIndex);
        }
        return best;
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
        SaveProgress();
        ShipLog.Info("<color=orange>Progress reset.</color>");
    }
}
