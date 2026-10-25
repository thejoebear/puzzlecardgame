using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Deterministic builder for campaign LevelData (indices 0..499).
/// Recipe-driven wave pacing; constellation t only scales recipe bands.
/// </summary>
public static class CampaignLevelGenerator
{
    public const int TotalLevels = 500;
    public const int LevelsPerConstellation = 10;

    public static readonly string[] ConstellationNames =
    {
        "The Silver Veil", "Glow of the Ancients", "The Celestial Forge", "Obsidian Expanse", "Nebula's Whisper",
        "Aurora Crown", "Midnight Orrery", "Crimson Meridian", "Pale Zodiac", "Echoing Quasar",
        "Frozen Helix", "Solar Archive", "Tidecaller Ring", "Ashen Spiral", "Gilded Horizon",
        "Void Cartography", "Stellar Monastery", "Ion Cathedral", "Dust of Empires", "Prism Lattice",
        "Nightglass Sea", "Binary Garden", "Copper Nova", "Silent Meridian", "Oracle Drift",
        "Sapphire Rift", "Hearth of Stars", "Umbral Codex", "Lumen Cascade", "Farthing Beacon",
        "Iridescent Gate", "Chrona Spire", "Woven Pulsar", "Ember Conclave", "Pearl of Andromeda",
        "Sable Compass", "Lyric Nebula", "Iron Constellation", "Verdant Orbit", "Crystal Tide",
        "Phantom Sextant", "Radiant Ledger", "Storm of Names", "Quiet Asterism", "Crown of Maps",
        "Deep Almanac", "Frontier Lucida", "Mythic Sextant", "Final Orrery", "Eternal Atlas"
    };

    public struct GeneratorInputs
    {
        public VisualTheme[] themes;
        public FactPack[] factPacks;
    }

    public static LevelData Build(int index, GeneratorInputs inputs, LevelData existing = null)
    {
        index = Mathf.Clamp(index, 0, TotalLevels - 1);
        int local = index % LevelsPerConstellation;
        int constellation = index / LevelsPerConstellation;
        var rng = new System.Random(10007 + index * 97);

        LevelRecipeId recipeId = LevelRecipeCatalog.GetRecipeForLocal(local, constellation);
        LevelPacingRole role = LevelRecipeCatalog.GetPacingRole(local);
        var profile = LevelRecipeCatalog.ScaleForCampaign(
            LevelRecipeCatalog.GetBaseProfile(recipeId), index);

        LevelData level = existing != null ? existing : ScriptableObject.CreateInstance<LevelData>();
        level.name = $"Level_{index + 1:D3}";

        string cName = constellation < ConstellationNames.Length
            ? ConstellationNames[constellation]
            : $"Constellation {constellation + 1}";

        level.recipeId = recipeId;
        level.pacingRole = role;
        level.difficultyIndex = index;
        level.dealSeed = 10007 + index * 97;
        level.isBossLevel = profile.isBoss || local == 9;
        level.isNebulaNode = profile.isNebulaNode || local == 3 || local == 7;
        level.levelName = level.isBossLevel
            ? $"{cName} — Boss"
            : $"{cName} — {RecipeShortName(recipeId)}";

        int cards = rng.Next(profile.minCards, profile.maxCards + 1);
        if (level.isBossLevel) cards = Mathf.Min(64, cards + 4);
        cards = Mathf.Clamp(cards, 12, 64);

        int catCount = Mathf.Clamp(profile.catCount, 2, 4);
        if (constellation == 0 && local < 2) catCount = 2;

        int slots = Mathf.Clamp(profile.foundationSlots, 2, 4);
        LevelEventType evt = profile.preferredEvent;
        if (evt == LevelEventType.TwinFoundations) slots = 2;

        bool mystery = profile.mysteryChance > 0.01f;
        float mysteryChance = profile.mysteryChance;
        bool anomalies = profile.useAnomalies;
        float anomalyChance = profile.anomalyChance;

        if (evt == LevelEventType.VeilWorld)
        {
            mystery = true;
            mysteryChance = Mathf.Max(mysteryChance, 0.48f);
        }
        if (evt == LevelEventType.AnomalyStorm)
        {
            anomalies = true;
            anomalyChance = Mathf.Max(anomalyChance, 0.34f);
        }

        int[] sizes = SplitCards(cards, catCount, rng);
        CardCategory[] cats = PickCategories(catCount, rng);

        level.categoryMappings = new List<CategoryFactMapping>();
        for (int i = 0; i < catCount; i++)
        {
            level.categoryMappings.Add(new CategoryFactMapping
            {
                category = cats[i],
                cardCount = sizes[i],
                factPack = FindFactPack(inputs.factPacks, cats[i])
            });
        }

        level.foundationSlots = slots;
        level.useMysteryCards = mystery;
        level.mysteryChance = mysteryChance;
        level.useAnomalies = anomalies;
        level.anomalyChance = anomalyChance;
        level.levelEvent = evt;

        // Optional Nebula branch: local 7 branches from local 3.
        if (local == 7)
        {
            level.branchFromIndex = constellation * LevelsPerConstellation + 3;
            level.branchOffset = new Vector2(0f, 160f);
            level.isNebulaNode = true;
        }
        else
        {
            level.branchFromIndex = -1;
            level.branchOffset = new Vector2(200f, 0f);
        }

        if (inputs.themes != null && inputs.themes.Length > 0)
            level.theme = inputs.themes[constellation % inputs.themes.Length];

        level.constellationShape = BuildShape(level.isBossLevel ? 6 : 4, index);

        CampaignDifficulty.StampOntoLevel(level, index);
        return level;
    }

    /// <summary>Build a daily using mid/late index + non-Teach recipe.</summary>
    public static LevelData BuildDaily(int dailyIndex, GeneratorInputs inputs, System.Random rng)
    {
        dailyIndex = Mathf.Clamp(dailyIndex, 20, TotalLevels - 1);
        LevelRecipeId recipe = LevelRecipeCatalog.PickDailyRecipe(dailyIndex, rng);
        LevelData level = Build(dailyIndex, inputs);
        level.recipeId = recipe;
        level.pacingRole = LevelPacingRole.Spike;
        level.difficultyIndex = dailyIndex;
        level.dealSeed = 900001 + dailyIndex * 131 + rng.Next(0, 997);
        level.levelName = $"Daily Challenge: {System.DateTime.Today.ToShortDateString()}";
        level.isBossLevel = recipe == LevelRecipeId.BossChoke;
        level.branchFromIndex = -1;

        var profile = LevelRecipeCatalog.ScaleForCampaign(
            LevelRecipeCatalog.GetBaseProfile(recipe), dailyIndex);
        // Re-apply event / mystery from forced daily recipe
        level.levelEvent = profile.preferredEvent;
        level.useMysteryCards = profile.mysteryChance > 0.01f;
        level.mysteryChance = profile.mysteryChance;
        level.useAnomalies = profile.useAnomalies;
        level.anomalyChance = profile.anomalyChance;
        CampaignDifficulty.StampOntoLevel(level, dailyIndex);
        return level;
    }

    private static string RecipeShortName(LevelRecipeId id)
    {
        switch (id)
        {
            case LevelRecipeId.Teach: return "Lesson";
            case LevelRecipeId.OpenExplore: return "Open Sky";
            case LevelRecipeId.CapacitySqueeze: return "Squeeze";
            case LevelRecipeId.OrderPuzzle: return "Order";
            case LevelRecipeId.DescendingStacks: return "Descent";
            case LevelRecipeId.FoundationFocus: return "Foundations";
            case LevelRecipeId.EventVeil: return "Veil";
            case LevelRecipeId.EventCrowd: return "Crowded";
            case LevelRecipeId.NebulaHard: return "Nebula";
            case LevelRecipeId.BossChoke: return "Boss";
            default: return "Star";
        }
    }

    private static int[] SplitCards(int total, int parts, System.Random rng)
    {
        int[] sizes = new int[parts];
        int remaining = total;
        for (int i = 0; i < parts; i++)
        {
            int left = parts - i;
            int maxForThis = remaining - (left - 1);
            int minForThis = Mathf.Max(3, remaining / left - 2);
            minForThis = Mathf.Min(minForThis, maxForThis);
            sizes[i] = i == parts - 1 ? remaining : rng.Next(minForThis, maxForThis + 1);
            remaining -= sizes[i];
        }
        System.Array.Sort(sizes);
        System.Array.Reverse(sizes);
        return sizes;
    }

    private static CardCategory[] PickCategories(int count, System.Random rng)
    {
        var all = (CardCategory[])System.Enum.GetValues(typeof(CardCategory));
        var list = new List<CardCategory>(all);
        for (int i = 0; i < list.Count; i++)
        {
            int r = rng.Next(i, list.Count);
            (list[i], list[r]) = (list[r], list[i]);
        }
        var result = new CardCategory[count];
        for (int i = 0; i < count; i++) result[i] = list[i % list.Count];
        return result;
    }

    private static FactPack FindFactPack(FactPack[] packs, CardCategory cat)
    {
        if (packs == null) return null;
        string key = cat.ToString();
        foreach (var p in packs)
        {
            if (p != null && p.name.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return p;
        }
        return packs.Length > 0 ? packs[0] : null;
    }

    private static List<Vector2> BuildShape(int points, int seed)
    {
        var shape = new List<Vector2>();
        float radius = 3f + (seed % 5) * 0.15f;
        for (int i = 0; i < points; i++)
        {
            float a = (Mathf.PI * 2f * i) / points - Mathf.PI / 2f;
            shape.Add(new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius));
        }
        if (points > 0) shape.Add(shape[0]);
        return shape;
    }

    public static int GetWeeklyFeaturedPage()
    {
        var cal = System.Globalization.CultureInfo.InvariantCulture.Calendar;
        int week = cal.GetWeekOfYear(System.DateTime.UtcNow,
            System.Globalization.CalendarWeekRule.FirstFourDayWeek,
            System.DayOfWeek.Monday);
        int year = System.DateTime.UtcNow.Year;
        return Mathf.Abs(year * 100 + week) % (TotalLevels / LevelsPerConstellation);
    }

    public static int GetWeeklyNumber()
    {
        var cal = System.Globalization.CultureInfo.InvariantCulture.Calendar;
        int week = cal.GetWeekOfYear(System.DateTime.UtcNow,
            System.Globalization.CalendarWeekRule.FirstFourDayWeek,
            System.DayOfWeek.Monday);
        return System.DateTime.UtcNow.Year * 100 + week;
    }
}
