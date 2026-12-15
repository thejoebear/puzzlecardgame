using UnityEngine;
using System.Collections.Generic;
using System;

/// <summary>
/// Date-seeded daily puzzle. Each day picks a named archetype so consecutive days
/// feel distinct (not independent random soup). Void is a scheduled archetype with
/// a dedicated tension package — no foundations, column pressure, mystery fog.
/// </summary>
public class DailyChallengeManager : MonoBehaviour
{
    public static DailyChallengeManager Instance;

    public LevelData dailyLevelTemplate;
    public List<FactPack> allFactPacks;

    public enum DailyArchetype
    {
        TwinBeams = 0,
        TripleVeil = 1,
        CapSqueeze = 2,
        LockArchive = 3,
        WideSky = 4,
        MysteryForge = 5,
        TheVoid = 6
    }

    public readonly struct DailyBrief
    {
        public readonly DailyArchetype Archetype;
        public readonly string Title;
        public readonly string OneLiner;
        public readonly bool IsVoid;
        public readonly int DateYmd;

        public DailyBrief(DailyArchetype archetype, string title, string oneLiner, bool isVoid, int dateYmd)
        {
            Archetype = archetype;
            Title = title;
            OneLiner = oneLiner;
            IsVoid = isVoid;
            DateYmd = dateYmd;
        }
    }

    void Awake()
    {
        Instance = this;
    }

    public static int TodayYmd()
    {
        DateTime t = DateTime.Today;
        return t.Year * 10000 + t.Month * 100 + t.Day;
    }

    public static int DateSeed(int ymd)
    {
        // Spread nearby calendar days across archetype space.
        unchecked
        {
            uint x = (uint)ymd;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            return (int)(x & 0x7fffffff);
        }
    }

    public DailyBrief GetTodayBrief()
    {
        return GetBriefForDate(TodayYmd());
    }

    public DailyBrief GetBriefForDate(int ymd)
    {
        DailyArchetype arch = PickArchetype(ymd);
        return Describe(arch, ymd);
    }

    public LevelData GenerateDailyLevel()
    {
        return GenerateDailyLevelForDate(TodayYmd());
    }

    public LevelData GenerateDailyLevelForDate(int ymd)
    {
        // Seed layout RNG from the date; archetype is a calendar rotation (not the same hash)
        // so consecutive days cycle Twin Beams → … → Void without clustering.
        int seed = DateSeed(ymd);
        UnityEngine.Random.State previous = UnityEngine.Random.state;
        UnityEngine.Random.InitState(seed);

        DailyArchetype arch = PickArchetype(ymd);
        DailyBrief brief = Describe(arch, ymd);

        LevelData level = ScriptableObject.CreateInstance<LevelData>();
        level.isDailyChallenge = true;
        level.isTheVoid = brief.IsVoid;
        level.dailyArchetypeId = arch.ToString();
        level.dailyBrief = brief.OneLiner;
        level.levelName = brief.Title;

        if (dailyLevelTemplate != null)
            level.theme = dailyLevelTemplate.theme;

        ApplyArchetype(level, arch);

        level.constellationShape = GenerateRandomShape(UnityEngine.Random.Range(5, 9));

        UnityEngine.Random.state = previous;
        return level;
    }

    private static DailyArchetype PickArchetype(int ymd)
    {
        // Rotate one archetype per calendar day (Void every 7th). Year offset avoids
        // locking the same weekday to the same mode forever.
        int y = ymd / 10000;
        int m = (ymd / 100) % 100;
        int d = ymd % 100;
        int dayOfYear = new DateTime(y, m, d).DayOfYear;
        int index = (dayOfYear + y * 3) % 7;
        if (index < 0) index += 7;
        return (DailyArchetype)index;
    }

    private static DailyBrief Describe(DailyArchetype arch, int ymd)
    {
        string dateLabel = FormatYmd(ymd);
        switch (arch)
        {
            case DailyArchetype.TwinBeams:
                return new DailyBrief(arch, $"Daily · Twin Beams · {dateLabel}",
                    "Two topics, tight board — clean clears win stars.", false, ymd);
            case DailyArchetype.TripleVeil:
                return new DailyBrief(arch, $"Daily · Triple Veil · {dateLabel}",
                    "Three topics under mystery fog. Astral Sight pays off.", false, ymd);
            case DailyArchetype.CapSqueeze:
                return new DailyBrief(arch, $"Daily · Cap Squeeze · {dateLabel}",
                    "Column height is capped. Stack with intent.", false, ymd);
            case DailyArchetype.LockArchive:
                return new DailyBrief(arch, $"Daily · Lock Archive · {dateLabel}",
                    "Some foundations start locked. Clear to open the next.", false, ymd);
            case DailyArchetype.WideSky:
                return new DailyBrief(arch, $"Daily · Wide Sky · {dateLabel}",
                    "Four topics, open sky — race the move targets.", false, ymd);
            case DailyArchetype.MysteryForge:
                return new DailyBrief(arch, $"Daily · Mystery Forge · {dateLabel}",
                    "Heavy mystery plus a soft column squeeze.", false, ymd);
            case DailyArchetype.TheVoid:
            default:
                return new DailyBrief(arch, $"Daily · The Void · {dateLabel}",
                    "No foundations. Clear pure category runs in the columns — under pressure.", true, ymd);
        }
    }

    private void ApplyArchetype(LevelData level, DailyArchetype arch)
    {
        switch (arch)
        {
            case DailyArchetype.TwinBeams:
                BuildCategories(level, 2, 8, 12);
                level.foundationSlots = 2;
                level.lockedFoundationSlots = 0;
                level.tableauCapacity = 0;
                SetMystery(level, chance: 0.12f, enabled: UnityEngine.Random.value > 0.45f);
                SetStars(level, 4.2f, 6.0f);
                SetCharges(level, sight: 2, pull: 2, nebula: 1);
                break;

            case DailyArchetype.TripleVeil:
                BuildCategories(level, 3, 7, 11);
                level.foundationSlots = 3;
                level.lockedFoundationSlots = 0;
                level.tableauCapacity = 0;
                SetMystery(level, chance: UnityEngine.Random.Range(0.28f, 0.42f), enabled: true);
                SetStars(level, 4.4f, 6.3f);
                SetCharges(level, sight: 3, pull: 2, nebula: 1);
                break;

            case DailyArchetype.CapSqueeze:
                BuildCategories(level, 3, 7, 11);
                level.foundationSlots = 3;
                level.lockedFoundationSlots = 0;
                level.tableauCapacity = UnityEngine.Random.Range(8, 11);
                SetMystery(level, chance: 0.15f, enabled: UnityEngine.Random.value > 0.55f);
                SetStars(level, 4.6f, 6.6f);
                SetCharges(level, sight: 2, pull: 2, nebula: 2);
                break;

            case DailyArchetype.LockArchive:
                BuildCategories(level, UnityEngine.Random.Range(3, 5), 7, 12);
                level.foundationSlots = Mathf.Clamp(level.categoryMappings.Count, 2, 4);
                level.lockedFoundationSlots = Mathf.Clamp(level.categoryMappings.Count - 2, 1, 2);
                level.tableauCapacity = 0;
                SetMystery(level, chance: 0.18f, enabled: UnityEngine.Random.value > 0.4f);
                SetStars(level, 4.5f, 6.5f);
                SetCharges(level, sight: 2, pull: 2, nebula: 1);
                break;

            case DailyArchetype.WideSky:
                BuildCategories(level, 4, 6, 10);
                level.foundationSlots = 4;
                level.lockedFoundationSlots = 0;
                level.tableauCapacity = 0;
                SetMystery(level, chance: 0.1f, enabled: false);
                SetStars(level, 4.0f, 5.8f);
                SetCharges(level, sight: 2, pull: 2, nebula: 1);
                break;

            case DailyArchetype.MysteryForge:
                BuildCategories(level, 3, 7, 11);
                level.foundationSlots = 3;
                level.lockedFoundationSlots = UnityEngine.Random.value > 0.6f ? 1 : 0;
                level.tableauCapacity = UnityEngine.Random.Range(9, 12);
                SetMystery(level, chance: UnityEngine.Random.Range(0.32f, 0.48f), enabled: true);
                SetStars(level, 4.7f, 6.8f);
                SetCharges(level, sight: 3, pull: 1, nebula: 2);
                break;

            case DailyArchetype.TheVoid:
                ApplyVoidPackage(level);
                break;
        }
    }

    /// <summary>
    /// Void tension: zero foundations, always-on column cap scaled to deck size,
    /// mystery fog, lean gravitational pull (foundations are gone), extra Nebula for reshuffles.
    /// </summary>
    private void ApplyVoidPackage(LevelData level)
    {
        BuildCategories(level, 3, 7, 11);
        int totalCards = 0;
        foreach (var m in level.categoryMappings) totalCards += m.cardCount;

        level.foundationSlots = 0;
        level.lockedFoundationSlots = 0;
        // Tight but fair: leave room for a full category run (~pack size) plus a little slack.
        int avgPack = Mathf.Max(7, totalCards / Mathf.Max(1, level.categoryMappings.Count));
        level.tableauCapacity = Mathf.Clamp(avgPack + UnityEngine.Random.Range(1, 3), 8, 12);

        SetMystery(level, chance: UnityEngine.Random.Range(0.22f, 0.36f), enabled: true);
        // Tableau-only clears burn moves — slightly looser star bands than campaign peers.
        SetStars(level, 5.0f, 7.2f);
        SetCharges(level, sight: 3, pull: 0, nebula: 3);
    }

    private void BuildCategories(LevelData level, int numCats, int minCount, int maxCountExclusive)
    {
        level.categoryMappings.Clear();
        if (allFactPacks == null || allFactPacks.Count == 0) return;

        List<FactPack> selectedPacks = new List<FactPack>(allFactPacks);
        for (int i = 0; i < selectedPacks.Count; i++)
        {
            FactPack temp = selectedPacks[i];
            int r = UnityEngine.Random.Range(i, selectedPacks.Count);
            selectedPacks[i] = selectedPacks[r];
            selectedPacks[r] = temp;
        }

        int take = Mathf.Min(numCats, selectedPacks.Count);
        for (int i = 0; i < take; i++)
        {
            FactPack pack = selectedPacks[i];
            if (pack == null) continue;
            var mapping = new CategoryFactMapping
            {
                category = pack.category,
                factPack = pack,
                cardCount = UnityEngine.Random.Range(minCount, maxCountExclusive)
            };
            level.categoryMappings.Add(mapping);
        }
    }

    private static void SetMystery(LevelData level, float chance, bool enabled)
    {
        level.useMysteryCards = enabled;
        level.mysteryChance = enabled ? chance : 0f;
    }

    private static void SetStars(LevelData level, float threeMul, float twoMul)
    {
        int totalCards = 0;
        foreach (var m in level.categoryMappings) totalCards += m.cardCount;
        level.threeStarMoves = Mathf.Max(20, (int)(totalCards * threeMul));
        level.twoStarMoves = Mathf.Max(level.threeStarMoves + 10, (int)(totalCards * twoMul));
    }

    private static void SetCharges(LevelData level, int sight, int pull, int nebula)
    {
        level.astralSightCharges = sight;
        level.gravitationalPullCharges = pull;
        level.nebulaCharges = nebula;
    }

    private static string FormatYmd(int ymd)
    {
        int y = ymd / 10000;
        int m = (ymd / 100) % 100;
        int d = ymd % 100;
        return $"{y:0000}-{m:00}-{d:00}";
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
        if (shape.Count > 0) shape.Add(shape[0]);
        return shape;
    }
}
