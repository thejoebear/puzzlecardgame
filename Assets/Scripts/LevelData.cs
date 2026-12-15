using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Serialization;

[System.Serializable]
public class CategoryFactMapping
{
    public CardCategory category;
    public FactPack factPack;
    public int cardCount = 13;
}

[CreateAssetMenu(fileName = "NewLevel", menuName = "Solitaire/LevelData")]
public class LevelData : ScriptableObject
{
    public string levelName;
    public List<CategoryFactMapping> categoryMappings = new List<CategoryFactMapping>();
    [Range(0, 4)] // 0 = The Void (tableau clears only)
    public int foundationSlots = 2;
    public VisualTheme theme;
    
    [Header("Mastery Thresholds (Moves)")]
    public int threeStarMoves = 80;
    public int twoStarMoves = 120;

    [Header("Puzzle Modifiers")]
    public bool useMysteryCards = false;
    [Range(0f, 1f)]
    public float mysteryChance = 0.2f;
    public bool useAnomalies = false;
    [Range(0f, 1f)]
    public float anomalyChance = 0.1f;
    public int tableauCapacity = 0; // 0 = infinite
public int lockedFoundationSlots = 0;

    [Header("Abilities (legacy per-level charges — unused)")]
    [Tooltip("Legacy field. Runtime spends Astral Coins via AbilityEconomy / AbilityEffect.coinCost.")]
    [FormerlySerializedAs("focusCharges")]
    public int astralSightCharges = 2;
    [Tooltip("Legacy field. Runtime spends Astral Coins via AbilityEconomy / AbilityEffect.coinCost.")]
    [FormerlySerializedAs("gravityCharges")]
    public int gravitationalPullCharges = 1;
    [Tooltip("Legacy field. Runtime spends Astral Coins via AbilityEconomy / AbilityEffect.coinCost.")]
    public int nebulaCharges = 1;

    [Header("Saga Map Settings")]
    public bool isNebulaNode = false;
    public int branchFromIndex = -1;
    public Vector2 branchOffset = new Vector2(200f, 0f);

    [Header("Win Visuals")]
    public List<Vector2> constellationShape; // Points in local space for the win constellation

    [Header("Daily runtime metadata")]
    [Tooltip("Set at runtime by DailyChallengeManager. Campaign assets leave these default.")]
    public bool isDailyChallenge;
    public bool isTheVoid;
    public string dailyArchetypeId;
    public string dailyBrief;
    /// <summary>yyyyMMdd the daily was generated for — used if a clear lands after local midnight.</summary>
    public int dailyDateYmd;

    // Helper to get categories list
public List<CardCategory> GetCategories()
    {
        List<CardCategory> cats = new List<CardCategory>();
        foreach(var m in categoryMappings) cats.Add(m.category);
        return cats;
    }
}
