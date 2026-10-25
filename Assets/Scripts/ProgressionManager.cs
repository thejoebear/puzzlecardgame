using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class ProgressionManager : MonoBehaviour
{
    public static ProgressionManager Instance;

    public bool unlockAllLevels = false;

    public static readonly int[] StarMilestones = { 25, 75, 150, 300, 500, 750, 1000, 1200 };
    public const int ShopCostAstralSight = 50;
    public const int ShopCostGravity = 100;
    public const int ShopCostNebula = 200;
    public const int ShopCostCosmicBack = 75;

    private SaveData currentSave;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadProgress();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void UnlockNextLevel(int completedIndex)
    {
        int local = completedIndex % CampaignLevelGenerator.LevelsPerConstellation;

        // Optional Nebula branch (local 7) unlocks when local 3 is cleared.
        if (local == 3)
            UnlockSpecific(completedIndex + 4);

        // Main path skips optional branch: after local 6, unlock local 8.
        int nextMain = local == 6 ? completedIndex + 2 : completedIndex + 1;
        if (local == 7)
        {
            // Branch clear grants coins already via stars; do not gate main path.
            SaveProgress();
            return;
        }

        if (nextMain > currentSave.lastUnlockedLevelIndex)
        {
            currentSave.lastUnlockedLevelIndex = nextMain;
            var level = GetOrCreateLevelProgress(nextMain);
            level.isUnlocked = true;
            SaveProgress();
        }
        else
        {
            UnlockSpecific(nextMain);
        }
    }

    public void UnlockSpecific(int index)
    {
        if (index < 0) return;
        var level = GetOrCreateLevelProgress(index);
        if (!level.isUnlocked)
        {
            level.isUnlocked = true;
            if (index > currentSave.lastUnlockedLevelIndex && (index % 10) != 7)
                currentSave.lastUnlockedLevelIndex = index;
            SaveProgress();
        }
    }

    public void SaveStars(int levelIndex, int stars)
    {
        var level = GetOrCreateLevelProgress(levelIndex);
        if (stars > level.stars)
        {
            level.stars = stars;
            SaveProgress();
            TryClaimStarMilestones();
            TryClaimConstellationChest(levelIndex / 10);
        }
    }

    public int GetStars(int levelIndex)
    {
        var level = currentSave.levelProgressList.FirstOrDefault(l => l.levelIndex == levelIndex);
        return level != null ? level.stars : 0;
    }

    public int GetTotalStars()
    {
        int total = 0;
        foreach (var lp in currentSave.levelProgressList)
            total += lp.stars;
        return total;
    }

    public int GetCoins() => currentSave.astralCoins;

    public void AddCoins(int amount)
    {
        if (amount == 0) return;
        currentSave.astralCoins += amount;
        SaveProgress();
    }

    public bool SpendCoins(int amount)
    {
        if (currentSave.astralCoins < amount) return false;
        currentSave.astralCoins -= amount;
        SaveProgress();
        return true;
    }

    public bool IsLevelUnlocked(int index)
    {
        if (unlockAllLevels || index == 0) return true;
        // Optional Nebula branch (local 7) opens when its parent (local 3) is starred.
        if ((index % CampaignLevelGenerator.LevelsPerConstellation) == 7)
        {
            int parent = index - 4;
            if (GetStars(parent) > 0) return true;
        }
        var level = currentSave.levelProgressList.FirstOrDefault(l => l.levelIndex == index);
        return level != null ? level.isUnlocked : (index <= currentSave.lastUnlockedLevelIndex);
    }

    public bool OwnsAstralSightUpgrade => currentSave.ownedAstralSightUpgrade;
    public bool OwnsGravitationalPullUpgrade => currentSave.ownedGravitationalPullUpgrade;
    public bool OwnsNebulaUpgrade => currentSave.ownedNebulaUpgrade;
    public int ShopCreditCharges => currentSave.shopCreditCharges;

    public bool IsShopOwned(int slot)
    {
        switch (slot)
        {
            case 0: return currentSave.ownedAstralSightUpgrade;
            case 1: return currentSave.ownedGravitationalPullUpgrade;
            case 2: return currentSave.ownedNebulaUpgrade;
            case 3: return currentSave.ownedCosmicCardBackSlot;
            default: return true;
        }
    }

    public int GetShopCost(int slot)
    {
        switch (slot)
        {
            case 0: return ShopCostAstralSight;
            case 1: return ShopCostGravity;
            case 2: return ShopCostNebula;
            case 3: return ShopCostCosmicBack;
            default: return 0;
        }
    }

    public bool TryPurchaseShopItem(int slot)
    {
        // Slot 3 owned: cycle equipped back instead of rebuying.
        if (slot == 3 && currentSave.ownedCosmicCardBackSlot)
        {
            CycleEquippedCardBack();
            return true;
        }

        if (IsShopOwned(slot)) return false;

        int cost = GetShopCost(slot);
        if (currentSave.shopCreditCharges > 0)
            currentSave.shopCreditCharges--;
        else if (!SpendCoins(cost))
            return false;

        switch (slot)
        {
            case 0: currentSave.ownedAstralSightUpgrade = true; break;
            case 1: currentSave.ownedGravitationalPullUpgrade = true; break;
            case 2: currentSave.ownedNebulaUpgrade = true; break;
            case 3:
                currentSave.ownedCosmicCardBackSlot = true;
                if (currentSave.unlockedCardBackConstellations != null &&
                    currentSave.unlockedCardBackConstellations.Count > 0)
                    currentSave.equippedCardBackConstellation = currentSave.unlockedCardBackConstellations[0];
                break;
            default: return false;
        }

        SaveProgress();
        return true;
    }

    public int GetShopBonusCharges(int abilityIndex)
    {
        switch (abilityIndex)
        {
            case 0: return currentSave.ownedAstralSightUpgrade ? 1 : 0;
            case 1: return currentSave.ownedGravitationalPullUpgrade ? 1 : 0;
            case 2: return currentSave.ownedNebulaUpgrade ? 1 : 0;
            default: return 0;
        }
    }

    public void TryClaimStarMilestones()
    {
        int total = GetTotalStars();
        bool changed = false;
        foreach (int milestone in StarMilestones)
        {
            if (total < milestone) continue;
            if (currentSave.claimedStarMilestones.Contains(milestone)) continue;

            currentSave.claimedStarMilestones.Add(milestone);
            currentSave.astralCoins += 15;
            if (milestone == 150 || milestone == 500)
                currentSave.shopCreditCharges++;
            // Cosmetic desire: mid/late milestones unlock a free constellation back slot credit.
            if (milestone == 300 || milestone == 750)
            {
                currentSave.ownedCosmicCardBackSlot = true;
                if (currentSave.unlockedCardBackConstellations.Count > 0 &&
                    currentSave.equippedCardBackConstellation < 0)
                    currentSave.equippedCardBackConstellation = currentSave.unlockedCardBackConstellations[0];
            }
            changed = true;
            string msg = milestone == 150 || milestone == 500
                ? $"Star milestone {milestone}! +15★ and a free shop credit"
                : milestone == 300 || milestone == 750
                    ? $"Star milestone {milestone}! +15★ — Cosmic card back unlocked"
                    : $"Star milestone {milestone}! +15★";
            RewardToast.Show(msg);
            Debug.Log($"<color=yellow>Star milestone {milestone} claimed.</color>");
        }
        if (changed) SaveProgress();
    }

    public bool HasClaimedConstellationChest(int constellationIndex) =>
        currentSave.claimedConstellationChests != null &&
        currentSave.claimedConstellationChests.Contains(constellationIndex);

    public bool IsConstellationComplete(int constellationIndex)
    {
        int start = constellationIndex * 10;
        for (int i = 0; i < 10; i++)
        {
            if (GetStars(start + i) <= 0) return false;
        }
        return true;
    }

    public bool TryClaimConstellationChest(int constellationIndex)
    {
        if (constellationIndex < 0) return false;
        if (currentSave.claimedConstellationChests.Contains(constellationIndex)) return false;
        if (!IsConstellationComplete(constellationIndex)) return false;

        currentSave.claimedConstellationChests.Add(constellationIndex);
        currentSave.astralCoins += 40;
        UnlockCardBackForConstellation(constellationIndex);
        SaveProgress();
        RewardToast.Show($"Constellation {constellationIndex + 1} cleared! +40★ & card back");
        Debug.Log($"<color=cyan>Constellation {constellationIndex + 1} chest claimed (+40 + cosmetic).</color>");
        return true;
    }

    public void UnlockCardBackForConstellation(int constellationIndex)
    {
        if (constellationIndex < 0) return;
        if (currentSave.unlockedCardBackConstellations == null)
            currentSave.unlockedCardBackConstellations = new List<int>();
        if (!currentSave.unlockedCardBackConstellations.Contains(constellationIndex))
            currentSave.unlockedCardBackConstellations.Add(constellationIndex);
        if (currentSave.ownedCosmicCardBackSlot && currentSave.equippedCardBackConstellation < 0)
            currentSave.equippedCardBackConstellation = constellationIndex;
    }

    public bool HasCardBackUnlock(int constellationIndex) =>
        currentSave.unlockedCardBackConstellations != null &&
        currentSave.unlockedCardBackConstellations.Contains(constellationIndex);

    public int EquippedCardBackConstellation => currentSave.equippedCardBackConstellation;

    public bool TryEquipCardBack(int constellationIndex)
    {
        if (!currentSave.ownedCosmicCardBackSlot) return false;
        if (constellationIndex >= 0 && !HasCardBackUnlock(constellationIndex)) return false;
        currentSave.equippedCardBackConstellation = constellationIndex;
        SaveProgress();
        return true;
    }

    public void CycleEquippedCardBack()
    {
        if (!currentSave.ownedCosmicCardBackSlot) return;
        var list = currentSave.unlockedCardBackConstellations;
        if (list == null || list.Count == 0)
        {
            currentSave.equippedCardBackConstellation = -1;
            SaveProgress();
            return;
        }
        int idx = list.IndexOf(currentSave.equippedCardBackConstellation);
        idx = (idx + 1) % list.Count;
        currentSave.equippedCardBackConstellation = list[idx];
        SaveProgress();
        string name = currentSave.equippedCardBackConstellation >= 0 &&
                      currentSave.equippedCardBackConstellation < CampaignLevelGenerator.ConstellationNames.Length
            ? CampaignLevelGenerator.ConstellationNames[currentSave.equippedCardBackConstellation]
            : "Default";
        RewardToast.Show($"Card back: {name}");
    }

    public bool TryClaimWeeklyBossReward(int weekNumber)
    {
        if (currentSave.lastWeeklyBossClaimWeek == weekNumber) return false;
        currentSave.lastWeeklyBossClaimWeek = weekNumber;
        currentSave.astralCoins += 30;
        SaveProgress();
        RewardToast.Show("Weekly featured boss! +30★ constellation bounty");
        return true;
    }

    public bool HasSeenTip(string tipId) =>
        currentSave.seenTips != null && currentSave.seenTips.Contains(tipId);

    public void MarkTipSeen(string tipId)
    {
        if (string.IsNullOrEmpty(tipId)) return;
        if (currentSave.seenTips == null) currentSave.seenTips = new List<string>();
        if (currentSave.seenTips.Contains(tipId)) return;
        currentSave.seenTips.Add(tipId);
        SaveProgress();
    }

    public void SetBatterySaver(bool on)
    {
        currentSave.batterySaver = on;
        SaveProgress();
    }

    public bool GetBatterySaver() => currentSave.batterySaver;

    public void SetVolumes(float music, float sfx)
    {
        currentSave.musicVolume = music;
        currentSave.sfxVolume = sfx;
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

    public void SaveProgress() => SaveSystem.Save(currentSave);

    private void LoadProgress()
    {
        currentSave = SaveSystem.Load();
        if (currentSave.levelProgressList == null)
            currentSave.levelProgressList = new List<LevelProgress>();
        if (currentSave.claimedStarMilestones == null)
            currentSave.claimedStarMilestones = new List<int>();
        if (currentSave.claimedConstellationChests == null)
            currentSave.claimedConstellationChests = new List<int>();
        if (currentSave.seenTips == null)
            currentSave.seenTips = new List<string>();
        if (currentSave.unlockedCardBackConstellations == null)
            currentSave.unlockedCardBackConstellations = new List<int>();
        if (currentSave.levelProgressList.Count == 0)
            currentSave.levelProgressList.Add(new LevelProgress { levelIndex = 0, isUnlocked = true });
    }

    public SaveData GetSaveData() => currentSave;
}
