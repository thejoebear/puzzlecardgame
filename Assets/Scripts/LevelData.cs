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

public enum LevelEventType
{
    None = 0,
    TwinFoundations = 1,
    VeilWorld = 2,
    CrowdedSky = 3,
    AnomalyStorm = 4
}

[CreateAssetMenu(fileName = "NewLevel", menuName = "Solitaire/LevelData")]
public class LevelData : ScriptableObject
{
    public string levelName;
    public List<CategoryFactMapping> categoryMappings = new List<CategoryFactMapping>();
    [Range(1, 4)]
    public int foundationSlots = 2;
    public VisualTheme theme;

    [Header("Recipe / Pacing")]
    public LevelRecipeId recipeId = LevelRecipeId.None;
    public LevelPacingRole pacingRole = LevelPacingRole.Mid;
    [Tooltip("Deterministic deal shuffle seed. 0 = legacy random shuffle.")]
    public int dealSeed = 0;
    [Tooltip("Difficulty curve index. -1 = use campaign level index. Daily sets this explicitly.")]
    public int difficultyIndex = -1;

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
    public LevelEventType levelEvent = LevelEventType.None;

    [Header("Difficulty Rules")]
    [Tooltip("Foundation builds must ascend by rank within a category.")]
    public bool strictSequencing = false;
    [Tooltip("Tableau stacks must descend by rank within a category.")]
    public bool descendingTableau = false;
    [Tooltip("Empty tableau columns only accept TOPIC or category capstones.")]
    public bool restrictEmptyTableau = false;
    [Tooltip("Disables tableau auto-clear; categories must finish on foundations.")]
    public bool foundationOnlyClear = false;

    [Header("Abilities (Scholar's Insight)")]
    [FormerlySerializedAs("focusCharges")]
    public int astralSightCharges = 2;
    [FormerlySerializedAs("gravityCharges")]
    public int gravitationalPullCharges = 1;
    public int nebulaCharges = 1;

    [Header("Saga Map Settings")]
    public bool isNebulaNode = false;
    public bool isBossLevel = false;
    public int branchFromIndex = -1;
    public Vector2 branchOffset = new Vector2(200f, 0f);

    [Header("Win Visuals")]
    public List<Vector2> constellationShape;

    public List<CardCategory> GetCategories()
    {
        List<CardCategory> cats = new List<CardCategory>();
        foreach (var m in categoryMappings) cats.Add(m.category);
        return cats;
    }

    public int TotalCards
    {
        get
        {
            int total = 0;
            if (categoryMappings == null) return 0;
            foreach (var m in categoryMappings) total += m.cardCount;
            return total;
        }
    }

    public int ResolveDifficultyIndex(int fallbackCampaignIndex)
    {
        return difficultyIndex >= 0 ? difficultyIndex : fallbackCampaignIndex;
    }
}
