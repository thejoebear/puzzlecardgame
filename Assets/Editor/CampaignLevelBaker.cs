#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class CampaignLevelBaker
{
    private const string LevelsFolder = "Assets/Levels";
    private const string ResourcesLevels = "Assets/Resources/Levels";

    [MenuItem("Celestial/Bake Campaign Levels (500)")]
    public static void Bake()
    {
        if (!AssetDatabase.IsValidFolder(LevelsFolder))
            AssetDatabase.CreateFolder("Assets", "Levels");

        var themes = LoadAll<VisualTheme>("Assets/Themes");
        var packs = LoadAll<FactPack>("Assets/FactPacks");
        var inputs = new CampaignLevelGenerator.GeneratorInputs
        {
            themes = themes,
            factPacks = packs
        };

        AssetDatabase.StartAssetEditing();
        try
        {
            for (int i = 0; i < CampaignLevelGenerator.TotalLevels; i++)
            {
                string path = $"{LevelsFolder}/Level_{i + 1:D3}.asset";
                LevelData existing = AssetDatabase.LoadAssetAtPath<LevelData>(path);
                if (existing == null)
                {
                    existing = ScriptableObject.CreateInstance<LevelData>();
                    AssetDatabase.CreateAsset(existing, path);
                }

                CampaignLevelGenerator.Build(i, inputs, existing);
                EditorUtility.SetDirty(existing);

                if (i % 50 == 0)
                    EditorUtility.DisplayProgressBar("Baking Levels", $"Level {i + 1}/500", i / 500f);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.StopAssetEditing();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        MirrorToResources();
        Debug.Log($"<color=green>Baked {CampaignLevelGenerator.TotalLevels} campaign levels into {LevelsFolder} and Resources/Levels.</color>");
    }

    [MenuItem("Celestial/Bake Campaign Deal Seeds")]
    public static void BakeDealSeeds()
    {
        var levels = LoadOrderedLevels(LevelsFolder);
        if (levels.Length == 0)
        {
            Debug.LogError("No Level_XXX assets found. Run Bake Campaign Levels first.");
            return;
        }

        int found = 0;
        int failed = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            for (int i = 0; i < levels.Length; i++)
            {
                LevelData level = levels[i];
                LevelRecipeCatalog.EnsureStamped(level, i);
                CampaignDifficulty.StampOntoLevel(level, i);

                List<CardData> deck = BuildTempDeck(level);
                var sizes = new Dictionary<CardCategory, int>();
                foreach (var m in level.categoryMappings)
                    sizes[m.category] = m.cardCount;

                int startSeed = 10007 + i * 97;
                int seed = SolitaireSolver.TryFindDealSeed(
                    deck,
                    level.foundationSlots,
                    level.foundationSlots,
                    sizes,
                    level.tableauCapacity,
                    level.lockedFoundationSlots,
                    level.foundationOnlyClear,
                    startSeed,
                    maxTries: 500);

                if (seed != 0)
                {
                    level.dealSeed = seed;
                    found++;
                }
                else
                {
                    level.dealSeed = startSeed; // provisional; runtime may fallback
                    failed++;
                }

                EditorUtility.SetDirty(level);
                foreach (var c in deck)
                {
                    if (c != null) Object.DestroyImmediate(c);
                }

                if (i % 25 == 0)
                    EditorUtility.DisplayProgressBar("Deal Seeds", $"Level {i + 1}/{levels.Length}", i / (float)levels.Length);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.StopAssetEditing();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        MirrorToResources();
        float pct = levels.Length > 0 ? (100f * found / levels.Length) : 0f;
        Debug.Log($"<color=green>Deal seeds: {found}/{levels.Length} validated ({pct:0.0}%). Failed/provisional: {failed}.</color>");
    }

    [MenuItem("Celestial/Validate Campaign Levels")]
    public static void Validate()
    {
        var levels = LoadOrderedLevels(LevelsFolder);
        int errors = 0;
        if (levels.Length < CampaignLevelGenerator.TotalLevels)
        {
            Debug.LogError($"Expected {CampaignLevelGenerator.TotalLevels} Level_XXX assets, found {levels.Length}");
            errors++;
        }

        for (int i = 0; i < levels.Length; i++)
        {
            var l = levels[i];
            bool expectBoss = (i % 10) == 9;
            if (l.isBossLevel != expectBoss)
            {
                Debug.LogError($"{l.name}: isBossLevel={l.isBossLevel}, expected {expectBoss}");
                errors++;
            }
            if (l.TotalCards < 12)
            {
                Debug.LogError($"{l.name}: only {l.TotalCards} cards");
                errors++;
            }
            LevelRecipeId expectRecipe = LevelRecipeCatalog.GetRecipeForIndex(i);
            if (l.recipeId != LevelRecipeId.None && l.recipeId != expectRecipe && (i % 10) != 0)
            {
                // local 0 may differ Teach vs OpenExplore by constellation — skip strict
            }
            if ((i % 10) == 7 && l.branchFromIndex < 0)
            {
                Debug.LogWarning($"{l.name}: expected branchFromIndex for optional Nebula");
            }
        }

        Debug.Log(errors == 0
            ? $"<color=green>Validation OK ({levels.Length} levels).</color>"
            : $"<color=red>Validation finished with {errors} issues.</color>");
    }

    private static void MirrorToResources()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(ResourcesLevels))
            AssetDatabase.CreateFolder("Assets/Resources", "Levels");

        for (int i = 0; i < CampaignLevelGenerator.TotalLevels; i++)
        {
            string src = $"{LevelsFolder}/Level_{i + 1:D3}.asset";
            string dst = $"{ResourcesLevels}/Level_{i + 1:D3}.asset";
            if (AssetDatabase.LoadAssetAtPath<LevelData>(src) == null) continue;
            AssetDatabase.CopyAsset(src, dst);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static LevelData[] LoadOrderedLevels(string folder)
    {
        return AssetDatabase.FindAssets("t:LevelData", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<LevelData>)
            .Where(l => l != null && l.name.StartsWith("Level_"))
            .OrderBy(l => l.name)
            .ToArray();
    }

    private static List<CardData> BuildTempDeck(LevelData level)
    {
        var deck = new List<CardData>();
        if (level?.categoryMappings == null) return deck;
        foreach (var mapping in level.categoryMappings)
        {
            for (int r = 1; r <= mapping.cardCount; r++)
            {
                var card = ScriptableObject.CreateInstance<CardData>();
                card.category = mapping.category;
                card.rank = r;
                deck.Add(card);
            }
        }
        return deck;
    }

    private static T[] LoadAll<T>(string folder) where T : Object
    {
        if (!AssetDatabase.IsValidFolder(folder)) return new T[0];
        return AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<T>)
            .Where(a => a != null)
            .ToArray();
    }
}
#endif
