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

    /// <summary>Sub-flavors on Void days so every seventh day still feels distinct.</summary>
    public enum VoidVariant
    {
        Tight = 0,
        Fog = 1,
        Deep = 2
    }

    public readonly struct DailyBrief
    {
        public readonly DailyArchetype Archetype;
        public readonly string Title;
        public readonly string OneLiner;
        public readonly bool IsVoid;
        public readonly VoidVariant VoidFlavor;
        public readonly int DateYmd;

        public DailyBrief(DailyArchetype archetype, string title, string oneLiner, bool isVoid, int dateYmd, VoidVariant voidFlavor = VoidVariant.Tight)
        {
            Archetype = archetype;
            Title = title;
            OneLiner = oneLiner;
            IsVoid = isVoid;
            VoidFlavor = voidFlavor;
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
        level.dailyDateYmd = ymd;
        level.dailyArchetypeId = brief.IsVoid
            ? $"TheVoid.{brief.VoidFlavor}"
            : arch.ToString();
        level.dailyBrief = brief.OneLiner;
        level.levelName = brief.Title;

        if (dailyLevelTemplate != null)
            level.theme = dailyLevelTemplate.theme;

        if (allFactPacks == null || allFactPacks.Count == 0)
        {
            ShipLog.Info("<color=orange>Daily Archive:</color> no FactPacks assigned — empty board.");
            UnityEngine.Random.state = previous;
            return level;
        }

        ApplyArchetype(level, arch, ymd);

        // Guard: archetype needs at least one category mapping to be playable.
        if (level.categoryMappings == null || level.categoryMappings.Count == 0)
        {
            ShipLog.Info("<color=orange>Daily Archive:</color> archetype produced zero categories.");
        }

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
        string one;
        switch (arch)
        {
            case DailyArchetype.TwinBeams:
                one = "Two topics, tight board — clean clears win stars.";
                break;
            case DailyArchetype.TripleVeil:
                one = "Three topics under mystery fog. Astral Sight pays off.";
                break;
            case DailyArchetype.CapSqueeze:
                one = ymd % 5 == 0
                    ? "Column height capped — and one foundation starts locked."
                    : "Column height is capped. Stack with intent.";
                break;
            case DailyArchetype.LockArchive:
                one = "Some foundations start locked. Clear to open the next.";
                break;
            case DailyArchetype.WideSky:
                one = "Four topics, open sky — race the move targets.";
                break;
            case DailyArchetype.MysteryForge:
                one = "Heavy mystery plus a soft column squeeze.";
                break;
            case DailyArchetype.TheVoid:
            default:
            {
                VoidVariant flavor = PickVoidVariant(ymd);
                return DescribeVoid(flavor, dateLabel, ymd);
            }
        }

        // Calendar tension: Void eve (tomorrow) or named Void-in-Nd (2–3d).
        int daysToVoid = DaysUntilNextVoid(ymd);
        if (daysToVoid == 1)
        {
            DateTime t = new DateTime(ymd / 10000, (ymd / 100) % 100, ymd % 100).AddDays(1);
            int ty = t.Year * 10000 + t.Month * 100 + t.Day;
            string eve = DisplayNameForArchetypeId($"TheVoid.{PickVoidVariant(ty)}");
            one += $" {eve} tomorrow — clear tonight so the streak survives.";
        }
        else if (daysToVoid >= 2 && daysToVoid <= 3)
        {
            string next = NextVoidShortLabel(ymd);
            if (!string.IsNullOrEmpty(next))
                one += $" {next} in {daysToVoid}d.";
        }

        string titlePrefix = DisplayNameForArchetypeId(arch.ToString()) ?? "Archive";
        return new DailyBrief(arch, $"Daily · {titlePrefix} · {dateLabel}", one, false, ymd);
    }

    /// <summary>True when today is Void or tomorrow is Void (eve pressure).</summary>
    public static bool IsVoidCalendarPressure(int fromYmd = 0)
    {
        return DaysUntilNextVoid(fromYmd) <= 1;
    }

    /// <summary>0 = today is Void; otherwise days until the next Void calendar beat.</summary>
    public static int DaysUntilNextVoid(int fromYmd = 0)
    {
        if (fromYmd <= 0) fromYmd = TodayYmd();
        int y = fromYmd / 10000;
        int m = (fromYmd / 100) % 100;
        int d = fromYmd % 100;
        DateTime start = new DateTime(y, m, d);
        for (int i = 0; i <= 7; i++)
        {
            DateTime day = start.AddDays(i);
            int ymd = day.Year * 10000 + day.Month * 100 + day.Day;
            if (PickArchetype(ymd) == DailyArchetype.TheVoid)
                return i;
        }
        return 7;
    }

    /// <summary>Whole hours left before local midnight (0–23). Streak dies at rollover.</summary>
    public static int HoursUntilLocalMidnight()
    {
        DateTime now = DateTime.Now;
        DateTime midnight = now.Date.AddDays(1);
        double hours = (midnight - now).TotalHours;
        if (hours <= 0) return 0;
        return Mathf.Clamp(Mathf.CeilToInt((float)hours), 0, 24);
    }

    /// <summary>Short clock for streak anxiety: "47m" under an hour, else "Nh".</summary>
    public static string StreakClockLabel()
    {
        DateTime now = DateTime.Now;
        DateTime midnight = now.Date.AddDays(1);
        double minutes = (midnight - now).TotalMinutes;
        if (minutes <= 0) return "0m";
        if (minutes < 60) return $"{Mathf.CeilToInt((float)minutes)}m";
        return $"{HoursUntilLocalMidnight()}h";
    }

    /// <summary>Short Void flavor label for tomorrow if tomorrow is Void; else null.</summary>
    public static string TomorrowVoidShortLabel()
    {
        DateTime t = DateTime.Today.AddDays(1);
        int ymd = t.Year * 10000 + t.Month * 100 + t.Day;
        if (PickArchetype(ymd) != DailyArchetype.TheVoid) return null;
        VoidVariant flavor = PickVoidVariant(ymd);
        return DisplayNameForArchetypeId($"TheVoid.{flavor}");
    }

    /// <summary>Named next Void flavor for countdown teasers (any day ahead).</summary>
    public static string NextVoidShortLabel(int fromYmd = 0)
    {
        if (fromYmd <= 0) fromYmd = TodayYmd();
        int days = DaysUntilNextVoid(fromYmd);
        if (days <= 0) return null;
        int y = fromYmd / 10000;
        int m = (fromYmd / 100) % 100;
        int d = fromYmd % 100;
        DateTime day = new DateTime(y, m, d).AddDays(days);
        int ymd = day.Year * 10000 + day.Month * 100 + day.Day;
        return DisplayNameForArchetypeId($"TheVoid.{PickVoidVariant(ymd)}");
    }

    /// <summary>Short preview of the next few calendar modes (menu/settings tease).</summary>
    public string BuildUpcomingModesLine(int days = 3)
    {
        var parts = new List<string>();
        DateTime start = DateTime.Today.AddDays(1);
        for (int i = 0; i < days; i++)
        {
            DateTime d = start.AddDays(i);
            int ymd = d.Year * 10000 + d.Month * 100 + d.Day;
            var brief = GetBriefForDate(ymd);
            string label = brief.IsVoid
                ? DisplayNameForArchetypeId($"TheVoid.{brief.VoidFlavor}")
                : DisplayNameForArchetypeId(brief.Archetype.ToString());
            if (brief.IsVoid) label = i == 0 ? "★ " + label + " (tomorrow)" : "★ " + label;
            parts.Add(label);
        }
        return parts.Count == 0 ? "" : "Coming up: " + string.Join(" → ", parts);
    }

    /// <summary>Compact 7-day calendar tension line (today marked; Void eve tagged).</summary>
    public string BuildWeekCalendarLine()
    {
        var parts = new List<string>();
        DateTime start = DateTime.Today;
        for (int i = 0; i < 7; i++)
        {
            DateTime d = start.AddDays(i);
            int ymd = d.Year * 10000 + d.Month * 100 + d.Day;
            var brief = GetBriefForDate(ymd);
            string tag = brief.IsVoid
                ? ShortVoidTag(brief.VoidFlavor)
                : ShortArchetypeTag(brief.Archetype);
            if (i == 0)
            {
                // Today is Void eve when tomorrow's cell is a Void ★.
                bool eve = DaysUntilNextVoid(ymd) == 1;
                tag = eve ? "[" + tag + " eve]" : "[" + tag + "]";
            }
            parts.Add(tag);
        }
        return "Week: " + string.Join(" · ", parts);
    }

    private static string ShortArchetypeTag(DailyArchetype arch)
    {
        switch (arch)
        {
            case DailyArchetype.TwinBeams: return "Twin";
            case DailyArchetype.TripleVeil: return "Veil";
            case DailyArchetype.CapSqueeze: return "Cap";
            case DailyArchetype.LockArchive: return "Lock";
            case DailyArchetype.WideSky: return "Wide";
            case DailyArchetype.MysteryForge: return "Forge";
            case DailyArchetype.TheVoid: return "Void";
            default: return "?";
        }
    }

    private static string ShortVoidTag(VoidVariant flavor)
    {
        switch (flavor)
        {
            case VoidVariant.Fog: return "Fog★";
            case VoidVariant.Deep: return "Deep★";
            default: return "Tight★";
        }
    }

    public static string DisplayNameForArchetypeId(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        switch (id)
        {
            case "TwinBeams": return "Twin Beams";
            case "TripleVeil": return "Triple Veil";
            case "CapSqueeze": return "Cap Squeeze";
            case "LockArchive": return "Lock Archive";
            case "WideSky": return "Wide Sky";
            case "MysteryForge": return "Mystery Forge";
            case "TheVoid": return "The Void";
            case "TheVoid.Tight": return "Tight Void";
            case "TheVoid.Fog": return "Fog Void";
            case "TheVoid.Deep": return "Deep Void";
            default: return id;
        }
    }

    public static VoidVariant PickVoidVariant(int ymd)
    {
        // Same calendar index as PickArchetype; each Void occurrence advances Tight → Fog → Deep.
        int y = ymd / 10000;
        int m = (ymd / 100) % 100;
        int d = ymd % 100;
        int rotation = new DateTime(y, m, d).DayOfYear + y * 3;
        int voidOccurrence = rotation / 7;
        int v = voidOccurrence % 3;
        if (v < 0) v += 3;
        return (VoidVariant)v;
    }

    private static DailyBrief DescribeVoid(VoidVariant flavor, string dateLabel, int ymd)
    {
        switch (flavor)
        {
            case VoidVariant.Fog:
                return new DailyBrief(DailyArchetype.TheVoid, $"Daily · Fog Void · {dateLabel}",
                    "Fog Void night. No foundations — Astral Sight is your lantern. Streak dies at midnight.", true, ymd, flavor);
            case VoidVariant.Deep:
                return new DailyBrief(DailyArchetype.TheVoid, $"Daily · Deep Void · {dateLabel}",
                    "Deep Void night. Four topics, lean caps — Nebula to reshuffle. Streak dies at midnight.", true, ymd, flavor);
            case VoidVariant.Tight:
            default:
                return new DailyBrief(DailyArchetype.TheVoid, $"Daily · Tight Void · {dateLabel}",
                    "Tight Void night. Brutal caps — pure runs or bust. Streak dies at midnight.", true, ymd, flavor);
        }
    }

    private void ApplyArchetype(LevelData level, DailyArchetype arch, int ymd)
    {
        switch (arch)
        {
            case DailyArchetype.TwinBeams:
                // Alternate lean vs dense packs so Twin Beams weeks don't clone each other.
                int twinMin = (ymd % 2 == 0) ? 8 : 9;
                int twinMax = twinMin + 4;
                BuildCategories(level, 2, twinMin, twinMax);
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
                // Soft squeeze every third Veil — still fog-first, not Cap Squeeze.
                level.tableauCapacity = (ymd % 21 == 0) ? UnityEngine.Random.Range(11, 14) : 0;
                SetMystery(level, chance: UnityEngine.Random.Range(0.28f, 0.42f), enabled: true);
                SetStars(level, 4.4f, 6.3f);
                SetCharges(level, sight: 3, pull: 2, nebula: 1);
                break;

            case DailyArchetype.CapSqueeze:
                BuildCategories(level, 3, 7, 11);
                level.foundationSlots = 3;
                // Occasional soft lock so Cap Squeeze doesn't feel identical every week.
                level.lockedFoundationSlots = (ymd % 5 == 0) ? 1 : 0;
                level.tableauCapacity = UnityEngine.Random.Range(8, 11);
                SetMystery(level, chance: 0.15f, enabled: UnityEngine.Random.value > 0.55f);
                SetStars(level, 4.6f, 6.6f);
                SetCharges(level, sight: 2, pull: 2, nebula: 2);
                break;

            case DailyArchetype.LockArchive:
                BuildCategories(level, UnityEngine.Random.Range(3, 5), 7, 12);
                level.foundationSlots = Mathf.Clamp(level.categoryMappings.Count, 2, 4);
                level.lockedFoundationSlots = Mathf.Clamp(level.categoryMappings.Count - 2, 1, 2);
                // Rare soft cap on Lock Archive for mix within the mode.
                level.tableauCapacity = (ymd % 11 == 0) ? UnityEngine.Random.Range(10, 13) : 0;
                SetMystery(level, chance: 0.18f, enabled: UnityEngine.Random.value > 0.4f);
                SetStars(level, 4.5f, 6.5f);
                SetCharges(level, sight: 2, pull: 2, nebula: 1);
                break;

            case DailyArchetype.WideSky:
                BuildCategories(level, 4, 6, 10);
                level.foundationSlots = 4;
                level.lockedFoundationSlots = 0;
                level.tableauCapacity = 0;
                // Light mist every other Wide Sky week — still reads open, not Forge.
                bool mist = (ymd / 7) % 2 == 0;
                SetMystery(level, chance: mist ? 0.14f : 0.1f, enabled: mist);
                SetStars(level, 4.0f, 5.8f);
                SetCharges(level, sight: mist ? 3 : 2, pull: 2, nebula: 1);
                break;

            case DailyArchetype.MysteryForge:
                BuildCategories(level, 3, 7, 11);
                level.foundationSlots = 3;
                level.lockedFoundationSlots = UnityEngine.Random.value > 0.6f ? 1 : 0;
                level.tableauCapacity = UnityEngine.Random.Range(9, 12);
                SetMystery(level, chance: UnityEngine.Random.Range(0.32f, 0.48f), enabled: true);
                SetStars(level, 4.7f, 6.8f);
                // Hotter Sight when mystery chance rolls high.
                int forgeSight = level.mysteryChance >= 0.4f ? 4 : 3;
                SetCharges(level, sight: forgeSight, pull: 1, nebula: 2);
                break;

            case DailyArchetype.TheVoid:
                ApplyVoidPackage(level, PickVoidVariant(ymd));
                break;
        }
    }

    /// <summary>
    /// Void tension: zero foundations + flavor-specific pressure (Tight / Fog / Deep).
    /// Gravitational Pull is sealed at runtime (no foundations to pull into).
    /// </summary>
    private void ApplyVoidPackage(LevelData level, VoidVariant flavor)
    {
        level.foundationSlots = 0;
        level.lockedFoundationSlots = 0;

        switch (flavor)
        {
            case VoidVariant.Fog:
                BuildCategories(level, 3, 7, 11);
                level.tableauCapacity = Mathf.Clamp(AvgPackSize(level) + 2, 9, 13);
                SetMystery(level, chance: UnityEngine.Random.Range(0.38f, 0.52f), enabled: true);
                SetStars(level, 5.1f, 7.3f);
                SetCharges(level, sight: 4, pull: 0, nebula: 2);
                break;

            case VoidVariant.Deep:
                BuildCategories(level, 4, 6, 10);
                level.tableauCapacity = Mathf.Clamp(AvgPackSize(level) + 1, 8, 11);
                SetMystery(level, chance: UnityEngine.Random.Range(0.18f, 0.28f), enabled: true);
                SetStars(level, 5.2f, 7.5f);
                SetCharges(level, sight: 2, pull: 0, nebula: 4);
                break;

            case VoidVariant.Tight:
            default:
                BuildCategories(level, 3, 7, 11);
                // Brutal cap: barely more than one full category run.
                level.tableauCapacity = Mathf.Clamp(AvgPackSize(level), 7, 10);
                SetMystery(level, chance: UnityEngine.Random.Range(0.15f, 0.25f), enabled: UnityEngine.Random.value > 0.35f);
                SetStars(level, 5.0f, 7.2f);
                SetCharges(level, sight: 2, pull: 0, nebula: 3);
                break;
        }
    }

    private static int AvgPackSize(LevelData level)
    {
        int totalCards = 0;
        foreach (var m in level.categoryMappings) totalCards += m.cardCount;
        return Mathf.Max(7, totalCards / Mathf.Max(1, level.categoryMappings.Count));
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
