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

    public int astralCoins = 0;
    public float musicVolume = 0.75f;
    public float sfxVolume = 0.75f;
    public bool batterySaver = false;

    // Shop permanent upgrades
    public bool ownedAstralSightUpgrade;
    public bool ownedGravitationalPullUpgrade;
    public bool ownedNebulaUpgrade;
    public int shopCreditCharges; // free claim for unowned shop slots from milestones

    // Meta rewards
    public List<int> claimedStarMilestones = new List<int>();
    public List<int> claimedConstellationChests = new List<int>();
    public int lastWeeklyBossClaimWeek = -1;

    // Cosmetics: constellation indices with unlocked card-backs; -1 = use level theme
    public List<int> unlockedCardBackConstellations = new List<int>();
    public int equippedCardBackConstellation = -1;
    public bool ownedCosmicCardBackSlot;

    // Onboarding tip flags (tip id strings)
    public List<string> seenTips = new List<string>();
}
