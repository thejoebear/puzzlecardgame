using UnityEngine;

/// <summary>
/// Difficulty from recipe profile, scaled by campaign index.
/// Applied at runtime so existing baked levels pick up recipes via EnsureStamped.
/// </summary>
public static class CampaignDifficulty
{
    public struct Profile
    {
        public bool strictSequencing;
        public bool descendingTableau;
        public bool restrictEmptyTableau;
        public bool foundationOnlyClear;
        public int tableauCapacity;
        public int lockedSlots;
        public int astralSightCharges;
        public int gravitationalPullCharges;
        public int nebulaCharges;
        public int threeStarMoves;
        public int twoStarMoves;
        public LevelRecipeId recipeId;
        public LevelPacingRole pacingRole;
    }

    public static Profile Evaluate(int levelIndex, LevelData level)
    {
        levelIndex = Mathf.Clamp(levelIndex, 0, CampaignLevelGenerator.TotalLevels - 1);
        if (level != null && level.difficultyIndex >= 0)
            levelIndex = Mathf.Clamp(level.difficultyIndex, 0, CampaignLevelGenerator.TotalLevels - 1);

        LevelRecipeId recipe = level != null && level.recipeId != LevelRecipeId.None
            ? level.recipeId
            : LevelRecipeCatalog.GetRecipeForIndex(levelIndex);

        LevelPacingRole role = level != null && level.recipeId != LevelRecipeId.None
            ? level.pacingRole
            : LevelRecipeCatalog.GetPacingRole(levelIndex % CampaignLevelGenerator.LevelsPerConstellation);

        var baseProfile = LevelRecipeCatalog.GetBaseProfile(recipe);
        baseProfile.role = role;
        var scaled = LevelRecipeCatalog.ScaleForCampaign(baseProfile, levelIndex);

        int cards = level != null ? Mathf.Max(12, level.TotalCards) : Mathf.RoundToInt((scaled.minCards + scaled.maxCards) * 0.5f);
        int slots = level != null ? Mathf.Clamp(level.foundationSlots, 2, 4) : scaled.foundationSlots;

        var p = new Profile
        {
            recipeId = recipe,
            pacingRole = role,
            strictSequencing = scaled.strictSequencing,
            descendingTableau = scaled.descendingTableau,
            restrictEmptyTableau = scaled.restrictEmptyTableau,
            foundationOnlyClear = scaled.foundationOnlyClear,
            tableauCapacity = scaled.tableauCapacity,
            lockedSlots = Mathf.Min(scaled.lockedSlots, slots - 1),
            astralSightCharges = scaled.astralSight,
            gravitationalPullCharges = scaled.gravitationalPull,
            nebulaCharges = scaled.nebula,
        };

        if (level != null && level.levelEvent == LevelEventType.CrowdedSky)
            p.tableauCapacity = Mathf.Max(4, (p.tableauCapacity > 0 ? p.tableauCapacity : 8) - 3);

        float starMult = scaled.starMult;
        if (level != null && level.levelEvent != LevelEventType.None) starMult -= 0.08f;
        if (p.strictSequencing) starMult += 0.1f;
        if (p.descendingTableau) starMult += 0.08f;
        p.threeStarMoves = Mathf.Max(18, Mathf.RoundToInt(cards * starMult));
        p.twoStarMoves = Mathf.RoundToInt(p.threeStarMoves * 1.45f);

        // Honor authored harder flags / tighter capacity when already stamped.
        if (level != null)
        {
            if (level.tableauCapacity > 0 && p.tableauCapacity > 0)
                p.tableauCapacity = Mathf.Min(level.tableauCapacity, p.tableauCapacity);
            else if (level.tableauCapacity > 0 && p.tableauCapacity == 0 && role != LevelPacingRole.Relief && role != LevelPacingRole.Teach)
                p.tableauCapacity = level.tableauCapacity;

            if (role != LevelPacingRole.Relief && role != LevelPacingRole.Teach)
            {
                p.lockedSlots = Mathf.Max(p.lockedSlots, level.lockedFoundationSlots);
                if (level.strictSequencing) p.strictSequencing = true;
                if (level.descendingTableau) p.descendingTableau = true;
                if (level.restrictEmptyTableau) p.restrictEmptyTableau = true;
                if (level.foundationOnlyClear) p.foundationOnlyClear = true;
            }

            p.lockedSlots = Mathf.Min(p.lockedSlots, slots - 1);
        }

        return p;
    }

    public static void Apply(SolitaireManager manager, int levelIndex, LevelData level)
    {
        if (manager == null) return;
        Profile p = Evaluate(levelIndex, level);

        manager.activeTableauCapacity = p.tableauCapacity;
        manager.activeLockedSlots = p.lockedSlots;
        manager.activeFoundationOnlyClear = p.foundationOnlyClear;
        manager.activeThreeStarMoves = p.threeStarMoves;
        manager.activeTwoStarMoves = p.twoStarMoves;

        SolitaireRules.SetDifficulty(new SolitaireRules.DifficultySettings
        {
            strictSequencing = p.strictSequencing,
            descendingTableau = p.descendingTableau,
            restrictEmptyTableau = p.restrictEmptyTableau,
            categorySizes = manager.activeCategorySizes
        });

        Debug.Log($"[Difficulty] L{levelIndex + 1} recipe={p.recipeId}/{p.pacingRole}: seq={p.strictSequencing} descTab={p.descendingTableau} " +
                  $"emptyRestrict={p.restrictEmptyTableau} foundationOnly={p.foundationOnlyClear} " +
                  $"cap={p.tableauCapacity} locks={p.lockedSlots} AS/GP/Neb={p.astralSightCharges}/{p.gravitationalPullCharges}/{p.nebulaCharges} " +
                  $"stars={p.threeStarMoves}/{p.twoStarMoves}");
    }

    public static void StampOntoLevel(LevelData level, int index)
    {
        if (level == null) return;
        if (level.recipeId == LevelRecipeId.None)
            level.recipeId = LevelRecipeCatalog.GetRecipeForIndex(index);
        level.pacingRole = LevelRecipeCatalog.GetPacingRole(index % CampaignLevelGenerator.LevelsPerConstellation);

        Profile p = Evaluate(index, level);
        level.strictSequencing = p.strictSequencing;
        level.descendingTableau = p.descendingTableau;
        level.restrictEmptyTableau = p.restrictEmptyTableau;
        level.foundationOnlyClear = p.foundationOnlyClear;
        level.tableauCapacity = p.tableauCapacity;
        level.lockedFoundationSlots = p.lockedSlots;
        level.astralSightCharges = p.astralSightCharges;
        level.gravitationalPullCharges = p.gravitationalPullCharges;
        level.nebulaCharges = p.nebulaCharges;
        level.threeStarMoves = p.threeStarMoves;
        level.twoStarMoves = p.twoStarMoves;
        level.recipeId = p.recipeId;
        level.pacingRole = p.pacingRole;
        if (level.difficultyIndex < 0) level.difficultyIndex = index;
        if (level.dealSeed == 0) level.dealSeed = 10007 + index * 97;
    }
}
