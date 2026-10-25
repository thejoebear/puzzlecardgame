using UnityEngine;

public enum LevelRecipeId
{
    None = 0,
    Teach = 1,
    OpenExplore = 2,
    CapacitySqueeze = 3,
    OrderPuzzle = 4,
    DescendingStacks = 5,
    FoundationFocus = 6,
    EventVeil = 7,
    EventCrowd = 8,
    NebulaHard = 9,
    BossChoke = 10
}

public enum LevelPacingRole
{
    Mid = 0,
    Teach = 1,
    Spike = 2,
    Relief = 3,
    Boss = 4
}

/// <summary>
/// Recipe library + per-constellation wave template. Global t only scales bands.
/// </summary>
public static class LevelRecipeCatalog
{
    public struct RecipeProfile
    {
        public LevelRecipeId id;
        public LevelPacingRole role;
        public int minCards;
        public int maxCards;
        public int catCount;
        public int foundationSlots;
        public bool strictSequencing;
        public bool descendingTableau;
        public bool restrictEmptyTableau;
        public bool foundationOnlyClear;
        public int tableauCapacity; // 0 = open
        public int lockedSlots;
        public int astralSight;
        public int gravitationalPull;
        public int nebula;
        public float mysteryChance;
        public bool useAnomalies;
        public float anomalyChance;
        public LevelEventType preferredEvent;
        public float starMult;
        public bool isNebulaNode;
        public bool isBoss;
    }

    /// <summary>Local index 0..9 wave inside each constellation.</summary>
    public static LevelRecipeId GetRecipeForLocal(int local, int constellation)
    {
        local = Mathf.Clamp(local, 0, 9);
        switch (local)
        {
            case 0:
                return constellation == 0 ? LevelRecipeId.Teach : LevelRecipeId.OpenExplore;
            case 1:
                return LevelRecipeId.OpenExplore;
            case 2:
                return (constellation % 2 == 0) ? LevelRecipeId.CapacitySqueeze : LevelRecipeId.OrderPuzzle;
            case 3:
                return LevelRecipeId.NebulaHard;
            case 4:
                return LevelRecipeId.OpenExplore; // Relief
            case 5:
                return PickSpike(constellation);
            case 6:
                return (constellation % 2 == 0) ? LevelRecipeId.FoundationFocus : LevelRecipeId.DescendingStacks;
            case 7:
                return LevelRecipeId.NebulaHard; // optional branch
            case 8:
                return LevelRecipeId.CapacitySqueeze; // Relief-prep / mid tension
            case 9:
                return LevelRecipeId.BossChoke;
            default:
                return LevelRecipeId.OpenExplore;
        }
    }

    public static LevelPacingRole GetPacingRole(int local)
    {
        switch (Mathf.Clamp(local, 0, 9))
        {
            case 0:
            case 1:
                return LevelPacingRole.Teach;
            case 3:
            case 5:
            case 7:
                return LevelPacingRole.Spike;
            case 4:
                return LevelPacingRole.Relief;
            case 9:
                return LevelPacingRole.Boss;
            default:
                return LevelPacingRole.Mid;
        }
    }

    public static LevelRecipeId GetRecipeForIndex(int index)
    {
        index = Mathf.Clamp(index, 0, CampaignLevelGenerator.TotalLevels - 1);
        int local = index % CampaignLevelGenerator.LevelsPerConstellation;
        int constellation = index / CampaignLevelGenerator.LevelsPerConstellation;
        return GetRecipeForLocal(local, constellation);
    }

    public static LevelRecipeId PickDailyRecipe(int dailyIndex, System.Random rng)
    {
        LevelRecipeId[] pool =
        {
            LevelRecipeId.CapacitySqueeze,
            LevelRecipeId.OrderPuzzle,
            LevelRecipeId.DescendingStacks,
            LevelRecipeId.FoundationFocus,
            LevelRecipeId.EventVeil,
            LevelRecipeId.EventCrowd,
            LevelRecipeId.NebulaHard,
            LevelRecipeId.BossChoke
        };
        return pool[rng.Next(0, pool.Length)];
    }

    public static RecipeProfile GetBaseProfile(LevelRecipeId id)
    {
        switch (id)
        {
            case LevelRecipeId.Teach:
                return P(id, LevelPacingRole.Teach, 12, 16, 2, 2,
                    seq: false, desc: false, empty: false, fOnly: false,
                    cap: 0, locks: 0, asC: 2, gp: 1, neb: 1,
                    mystery: 0f, anom: false, aChance: 0f, evt: LevelEventType.None, star: 2.4f);
            case LevelRecipeId.OpenExplore:
                return P(id, LevelPacingRole.Relief, 14, 22, 2, 3,
                    seq: false, desc: false, empty: false, fOnly: false,
                    cap: 0, locks: 0, asC: 2, gp: 1, neb: 1,
                    mystery: 0.1f, anom: false, aChance: 0f, evt: LevelEventType.None, star: 2.2f);
            case LevelRecipeId.CapacitySqueeze:
                return P(id, LevelPacingRole.Spike, 18, 28, 3, 3,
                    seq: true, desc: false, empty: true, fOnly: false,
                    cap: 6, locks: 1, asC: 1, gp: 1, neb: 0,
                    mystery: 0.2f, anom: false, aChance: 0f, evt: LevelEventType.CrowdedSky, star: 1.7f);
            case LevelRecipeId.OrderPuzzle:
                return P(id, LevelPacingRole.Spike, 16, 26, 3, 3,
                    seq: true, desc: false, empty: true, fOnly: false,
                    cap: 7, locks: 1, asC: 1, gp: 0, neb: 1,
                    mystery: 0.15f, anom: false, aChance: 0f, evt: LevelEventType.None, star: 1.85f);
            case LevelRecipeId.DescendingStacks:
                return P(id, LevelPacingRole.Mid, 20, 32, 3, 3,
                    seq: true, desc: true, empty: true, fOnly: false,
                    cap: 7, locks: 1, asC: 1, gp: 0, neb: 0,
                    mystery: 0.2f, anom: false, aChance: 0f, evt: LevelEventType.None, star: 1.75f);
            case LevelRecipeId.FoundationFocus:
                return P(id, LevelPacingRole.Mid, 18, 30, 3, 3,
                    seq: true, desc: false, empty: true, fOnly: true,
                    cap: 8, locks: 1, asC: 1, gp: 1, neb: 0,
                    mystery: 0.18f, anom: false, aChance: 0f, evt: LevelEventType.None, star: 1.8f);
            case LevelRecipeId.EventVeil:
                return P(id, LevelPacingRole.Spike, 18, 28, 3, 3,
                    seq: true, desc: false, empty: true, fOnly: false,
                    cap: 7, locks: 1, asC: 1, gp: 0, neb: 1,
                    mystery: 0.48f, anom: false, aChance: 0f, evt: LevelEventType.VeilWorld, star: 1.7f);
            case LevelRecipeId.EventCrowd:
                return P(id, LevelPacingRole.Spike, 20, 30, 3, 3,
                    seq: true, desc: false, empty: true, fOnly: false,
                    cap: 5, locks: 1, asC: 1, gp: 0, neb: 0,
                    mystery: 0.2f, anom: false, aChance: 0f, evt: LevelEventType.CrowdedSky, star: 1.65f);
            case LevelRecipeId.NebulaHard:
                return P(id, LevelPacingRole.Spike, 22, 34, 3, 3,
                    seq: true, desc: true, empty: true, fOnly: false,
                    cap: 6, locks: 2, asC: 1, gp: 0, neb: 0,
                    mystery: 0.28f, anom: true, aChance: 0.28f, evt: LevelEventType.AnomalyStorm, star: 1.55f,
                    nebulaNode: true);
            case LevelRecipeId.BossChoke:
                return P(id, LevelPacingRole.Boss, 28, 42, 4, 4,
                    seq: true, desc: true, empty: true, fOnly: true,
                    cap: 5, locks: 2, asC: 1, gp: 0, neb: 0,
                    mystery: 0.3f, anom: true, aChance: 0.22f, evt: LevelEventType.None, star: 1.4f,
                    boss: true);
            default:
                return GetBaseProfile(LevelRecipeId.OpenExplore);
        }
    }

    /// <summary>Scale recipe bands by constellation progress (0..1).</summary>
    public static RecipeProfile ScaleForCampaign(RecipeProfile p, int levelIndex)
    {
        float t = levelIndex / (float)(CampaignLevelGenerator.TotalLevels - 1);
        int constellation = levelIndex / CampaignLevelGenerator.LevelsPerConstellation;

        // Late game: push card counts up within recipe band.
        int cardsMin = Mathf.RoundToInt(Mathf.Lerp(p.minCards, p.minCards + 8, t));
        int cardsMax = Mathf.RoundToInt(Mathf.Lerp(p.maxCards, Mathf.Min(64, p.maxCards + 14), t));
        p.minCards = cardsMin;
        p.maxCards = Mathf.Max(cardsMin, cardsMax);

        if (constellation >= 2 && p.catCount < 4 && p.role != LevelPacingRole.Teach && p.role != LevelPacingRole.Relief)
            p.catCount = Mathf.Min(4, p.catCount + 1);

        if (constellation >= 1 && p.role != LevelPacingRole.Teach && p.role != LevelPacingRole.Relief)
        {
            if (!p.restrictEmptyTableau) p.restrictEmptyTableau = true;
            if (p.lockedSlots < 1 && p.foundationSlots > 1) p.lockedSlots = 1;
        }

        if (t >= 0.55f && p.foundationSlots >= 4 && p.role == LevelPacingRole.Boss)
            p.lockedSlots = Mathf.Min(3, p.foundationSlots - 1);

        // Relief stays softer than prior boss.
        if (p.role == LevelPacingRole.Relief || p.role == LevelPacingRole.Teach)
        {
            p.tableauCapacity = 0;
            p.lockedSlots = 0;
            p.foundationOnlyClear = false;
            p.descendingTableau = false;
            if (p.role == LevelPacingRole.Teach) p.strictSequencing = false;
            p.astralSight = Mathf.Max(p.astralSight, 2);
            p.gravitationalPull = Mathf.Max(p.gravitationalPull, 1);
            p.nebula = Mathf.Max(p.nebula, 1);
            p.starMult = Mathf.Max(p.starMult, 2.1f);
        }

        if (p.isBoss)
        {
            p.gravitationalPull = 0;
            p.nebula = 0;
            p.astralSight = t < 0.7f ? 1 : 0;
        }

        return p;
    }

    public static void EnsureStamped(LevelData level, int index)
    {
        if (level == null) return;
        if (level.recipeId == LevelRecipeId.None)
        {
            level.recipeId = GetRecipeForIndex(index);
            level.pacingRole = GetPacingRole(index % CampaignLevelGenerator.LevelsPerConstellation);
        }
        if (level.dealSeed == 0)
            level.dealSeed = 10007 + index * 97;
        if (level.difficultyIndex < 0)
            level.difficultyIndex = index;
    }

    private static LevelRecipeId PickSpike(int constellation)
    {
        switch (constellation % 4)
        {
            case 0: return LevelRecipeId.CapacitySqueeze;
            case 1: return LevelRecipeId.OrderPuzzle;
            case 2: return LevelRecipeId.EventVeil;
            default: return LevelRecipeId.EventCrowd;
        }
    }

    private static RecipeProfile P(
        LevelRecipeId id, LevelPacingRole role,
        int minC, int maxC, int cats, int slots,
        bool seq, bool desc, bool empty, bool fOnly,
        int cap, int locks, int asC, int gp, int neb,
        float mystery, bool anom, float aChance, LevelEventType evt, float star,
        bool nebulaNode = false, bool boss = false)
    {
        return new RecipeProfile
        {
            id = id,
            role = role,
            minCards = minC,
            maxCards = maxC,
            catCount = cats,
            foundationSlots = slots,
            strictSequencing = seq,
            descendingTableau = desc,
            restrictEmptyTableau = empty,
            foundationOnlyClear = fOnly,
            tableauCapacity = cap,
            lockedSlots = locks,
            astralSight = asC,
            gravitationalPull = gp,
            nebula = neb,
            mysteryChance = mystery,
            useAnomalies = anom,
            anomalyChance = aChance,
            preferredEvent = evt,
            starMult = star,
            isNebulaNode = nebulaNode,
            isBoss = boss
        };
    }
}
