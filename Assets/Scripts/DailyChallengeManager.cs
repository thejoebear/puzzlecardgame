using UnityEngine;
using System.Collections.Generic;
using System;

public class DailyChallengeManager : MonoBehaviour
{
    public static DailyChallengeManager Instance;

    public LevelData dailyLevelTemplate; // To copy theme and basic settings
    public List<FactPack> allFactPacks;

    void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// Builds today's shared daily level. Leaves UnityEngine.Random seeded from the date so the
    /// subsequent deal shuffle stays deterministic — callers must restore Random.state afterward
    /// (see MainMenuManager.StartDailyChallenge).
    /// </summary>
    public LevelData GenerateDailyLevel()
    {
        int seed = DateTime.Today.Year * 10000 + DateTime.Today.Month * 100 + DateTime.Today.Day;
        UnityEngine.Random.InitState(seed);

        LevelData level = ScriptableObject.CreateInstance<LevelData>();
        level.levelName = $"Daily Challenge: {DateTime.Today.ToShortDateString()}";

        if (dailyLevelTemplate != null)
        {
            level.theme = dailyLevelTemplate.theme;
        }

        // 2. Randomize Categories (2 to 4)
        int numCats = UnityEngine.Random.Range(2, 5);
        List<FactPack> selectedPacks = allFactPacks != null
            ? new List<FactPack>(allFactPacks)
            : new List<FactPack>();
        for (int i = 0; i < selectedPacks.Count; i++)
        {
            FactPack temp = selectedPacks[i];
            int r = UnityEngine.Random.Range(i, selectedPacks.Count);
            selectedPacks[i] = selectedPacks[r];
            selectedPacks[r] = temp;
        }

        // Drop null packs so empty/broken lists cannot produce a 0-card softlock Daily
        selectedPacks.RemoveAll(p => p == null);
        if (selectedPacks.Count == 0 && dailyLevelTemplate != null)
        {
            Debug.LogWarning("[Daily] No fact packs available; falling back to template categoryMappings.");
            if (dailyLevelTemplate.categoryMappings != null)
            {
                level.categoryMappings = new List<CategoryFactMapping>(dailyLevelTemplate.categoryMappings);
                return level;
            }
        }

        int totalCards = 0;
        for (int i = 0; i < numCats && i < selectedPacks.Count; i++)
        {
            FactPack pack = selectedPacks[i];
            if (pack == null) continue;

            int count = UnityEngine.Random.Range(6, 13);

            CategoryFactMapping mapping = new CategoryFactMapping();
            mapping.category = pack.category;
            mapping.factPack = pack;
            mapping.cardCount = count;
            level.categoryMappings.Add(mapping);
            totalCards += count;
        }

        // 3. Randomize Slots and Thresholds
        bool isTheVoid = (UnityEngine.Random.value < 0.15f); // 15% chance for The Void
        level.foundationSlots = isTheVoid ? 0 : UnityEngine.Random.Range(2, 5);

        if (isTheVoid) level.levelName = "DAILY ARCHIVE: THE VOID";

        level.threeStarMoves = (int)(totalCards * 4.5f);
        level.twoStarMoves = (int)(totalCards * 6.5f);

        // 4. Randomize Modifiers
        level.useMysteryCards = (UnityEngine.Random.value > 0.3f);
        level.mysteryChance = UnityEngine.Random.Range(0.1f, 0.4f);

        if (UnityEngine.Random.value > 0.5f)
            level.tableauCapacity = UnityEngine.Random.Range(8, 13);
        else
            level.tableauCapacity = 0; // Infinite

        if (!isTheVoid && level.foundationSlots > 1 && numCats > 2 && UnityEngine.Random.value > 0.5f)
        {
            // Never lock every slot — leave at least one open (independent of category count)
            int maxLocked = level.foundationSlots - 1;
            level.lockedFoundationSlots = UnityEngine.Random.Range(1, maxLocked + 1);
        }
        else
        {
            level.lockedFoundationSlots = 0;
        }

        level.astralSightCharges = UnityEngine.Random.Range(2, 4);
        level.gravitationalPullCharges = UnityEngine.Random.Range(2, 3);
        level.nebulaCharges = UnityEngine.Random.Range(1, 3);

        level.constellationShape = GenerateRandomShape(UnityEngine.Random.Range(5, 9));

        if (totalCards <= 0 && dailyLevelTemplate != null && dailyLevelTemplate.categoryMappings != null
            && dailyLevelTemplate.categoryMappings.Count > 0)
        {
            Debug.LogWarning("[Daily] Built 0-card deck; falling back to template categoryMappings.");
            level.categoryMappings = new List<CategoryFactMapping>(dailyLevelTemplate.categoryMappings);
        }

        return level;
    }

    private List<Vector2> GenerateRandomShape(int points)
    {
        List<Vector2> shape = new List<Vector2>();
        float radius = 4f;
        for (int i = 0; i < points; i++)
        {
            float angle = (i / (float)points) * Mathf.PI * 2;
            float r = UnityEngine.Random.Range(radius * 0.5f, radius);
            shape.Add(new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r));
        }
        // Close the loop
        if (shape.Count > 0) shape.Add(shape[0]);
        return shape;
    }
}
