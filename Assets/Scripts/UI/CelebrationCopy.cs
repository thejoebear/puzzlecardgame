using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Central win/lose celebration copy + presentation tuning (layout/typography/color/gates).
/// Vocabulary atoms (CHASE/NEXT/MAP/DAILY/APEX/SAGA/PERFECT/MOVES/…) compose CTAs, headlines, and tips.
/// Shared panel helpers: PrepareCtaLabel, FindDeep, ApplyCtaRowLayout, ApplyCtaLayoutElement, SetLabelAlpha, TitleCaseWord.
/// Iterate here without touching juice VFX. Do not wire FeelFeedback / panel juice here.
/// </summary>
public static class CelebrationCopy
{
    /// <summary>Shared CTA label typography for victory Next/Replay and lose Restart/MAP.</summary>
    public static void PrepareCtaLabel(TextMeshProUGUI label)
    {
        if (label == null) return;
        label.enableAutoSizing = true;
        label.fontSizeMin = CtaFontSizeMin;
        label.fontSizeMax = Mathf.Max(label.fontSizeMax, CtaFontSizeMax);
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.enableWordWrapping = false;
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.Center;
    }

    /// <summary>Shared HorizontalLayoutGroup settings for celebration CTA rows.</summary>
    public static void ApplyCtaRowLayout(HorizontalLayoutGroup row)
    {
        if (row == null) return;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        row.childControlWidth = true;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.spacing = Mathf.Max(row.spacing, CtaRowMinSpacing);
    }

    /// <summary>Ensure a LayoutElement with preferred/min/flexible width for a CTA button.</summary>
    public static LayoutElement ApplyCtaLayoutElement(GameObject go, float preferredWidth, float flexibleWidth)
    {
        if (go == null) return null;
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.preferredWidth = Mathf.Max(le.preferredWidth, preferredWidth);
        le.minWidth = Mathf.Max(le.minWidth, preferredWidth * CtaMinWidthFactor);
        le.flexibleWidth = flexibleWidth;
        return le;
    }

    /// <summary>Set TMP label alpha (gate dim / restore) without changing RGB.</summary>
    public static void SetLabelAlpha(TextMeshProUGUI label, float alpha)
    {
        if (label == null) return;
        Color c = label.color;
        c.a = alpha;
        label.color = c;
    }

    /// <summary>Title-case an ALL CAPS (or mixed) vocabulary atom for tips/titles.</summary>
    public static string TitleCaseWord(string word)
    {
        if (string.IsNullOrEmpty(word)) return word;
        if (word.Length == 1) return word.ToUpperInvariant();
        return char.ToUpperInvariant(word[0]) + word.Substring(1).ToLowerInvariant();
    }

    /// <summary>Find a child by path candidates, then by leaf name (includes inactive).</summary>
    public static Transform FindDeep(Component root, params string[] paths)
    {
        if (root == null) return null;
        Transform transform = root.transform;
        foreach (string path in paths)
        {
            if (string.IsNullOrEmpty(path)) continue;
            Transform t = transform.Find(path);
            if (t != null) return t;
        }
        if (paths.Length == 0) return null;
        string leaf = paths[0];
        int slash = leaf.LastIndexOf('/');
        if (slash >= 0) leaf = leaf.Substring(slash + 1);
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == leaf) return t;
        }
        return null;
    }

    #region Tuning — stars, gates, layout, typography, color
    public const int MaxStars = 3;
    public const int TwoStarCount = 2;
    public const int OneStarCount = 1;

    /// <summary>Astral coins granted per earned star on clear.</summary>
    public const int CoinsPerStar = 5;

    /// <summary>Normalize 2★ band so it is never tighter than the 3★ line.</summary>
    public static void NormalizeStarBands(ref int threeStarMoves, ref int twoStarMoves)
    {
        if (twoStarMoves < threeStarMoves)
            twoStarMoves = threeStarMoves;
    }

    /// <summary>Star count from move thresholds (3★ / 2★ bands; else 1★).</summary>
    public static int StarsFromMoves(int moves, int threeStarMoves, int twoStarMoves)
    {
        NormalizeStarBands(ref threeStarMoves, ref twoStarMoves);
        if (IsWithinThreeStarBand(moves, threeStarMoves)) return MaxStars;
        if (IsWithinTwoStarBand(moves, twoStarMoves)) return TwoStarCount;
        return OneStarCount;
    }

    public static int ClampStars(int stars) => Mathf.Clamp(stars, 0, MaxStars);

    public static int CoinsFromStars(int stars) => ClampStars(stars) * CoinsPerStar;

    /// <summary>Max lines in the victory star summary block (grade + context).</summary>
    public const int SummaryMaxLines = 4;

    public static string SummaryLineBreak => "\n";

    /// <summary>Append a non-empty summary line while under SummaryMaxLines.</summary>
    public static void TryAddSummaryLine(System.Collections.Generic.List<string> lines, string line)
    {
        if (lines == null || string.IsNullOrEmpty(line) || lines.Count >= SummaryMaxLines) return;
        lines.Add(line);
    }

    /// <summary>
    /// Grade only during star ignition — best/chase tips wait so copy does not overlap star pops.
    /// </summary>
    public static string BuildStarSummaryImmediate(string gradeLine)
    {
        var lines = new System.Collections.Generic.List<string>();
        TryAddSummaryLine(lines, gradeLine);
        return string.Join(SummaryLineBreak, lines);
    }

    /// <summary>Legacy overload — best is deferred with tips to avoid ignition overlap.</summary>
    public static string BuildStarSummaryImmediate(string gradeLine, string bestLine) =>
        BuildStarSummaryImmediate(gradeLine);

    /// <summary>
    /// Deferred tip block after ignition: best → threshold → boss → daily → unlock → finale.
    /// Cap is remaining SummaryMaxLines after the immediate grade line.
    /// </summary>
    public static string BuildStarSummaryTipBlock(
        string bestLine,
        string thresholdHint,
        string bossLine,
        string dailyLine,
        string unlockLine,
        string finaleLine,
        int maxLines = SummaryMaxLines - 1)
    {
        var lines = new System.Collections.Generic.List<string>();
        int cap = Mathf.Max(0, maxLines);
        if (cap <= 0) return "";
        TryAddSummaryLineCapped(lines, bestLine, cap);
        TryAddSummaryLineCapped(lines, thresholdHint, cap);
        TryAddSummaryLineCapped(lines, bossLine, cap);
        TryAddSummaryLineCapped(lines, dailyLine, cap);
        TryAddSummaryLineCapped(lines, unlockLine, cap);
        TryAddSummaryLineCapped(lines, finaleLine, cap);
        return string.Join(SummaryLineBreak, lines);
    }

    public static void TryAddSummaryLineCapped(
        System.Collections.Generic.List<string> lines, string line, int maxLines)
    {
        if (lines == null || string.IsNullOrEmpty(line) || lines.Count >= maxLines) return;
        lines.Add(line);
    }

    public static string JoinSummaryParts(string immediate, string tips)
    {
        if (string.IsNullOrEmpty(tips)) return immediate ?? "";
        if (string.IsNullOrEmpty(immediate)) return tips;
        return immediate + SummaryLineBreak + tips;
    }

    /// <summary>
    /// Cap density: grade + up to 3 context lines.
    /// Order: best → threshold → boss → daily → unlock → finale.
    /// </summary>
    public static string BuildStarSummaryText(
        string gradeLine,
        string bestLine,
        string thresholdHint,
        string bossLine,
        string dailyLine,
        string unlockLine,
        string finaleLine) =>
        JoinSummaryParts(
            BuildStarSummaryImmediate(gradeLine),
            BuildStarSummaryTipBlock(bestLine, thresholdHint, bossLine, dailyLine, unlockLine, finaleLine));

    /// <summary>
    /// Buffer after ignition settle before tips start — avoids tip/star-pop overlap.
    /// Continue CTA may undim at settle; tips wait this extra beat.
    /// </summary>
    public const float SummaryTipRevealBufferSeconds = 0.16f;
    /// <summary>Stagger between deferred tip lines after ignition settle.</summary>
    public const float SummaryTipStaggerSeconds = 0.14f;
    public const float SummaryTipStaggerMinSeconds = 0.06f;
    public const float SummaryTipStaggerMaxSeconds = 0.35f;

    public static float ClampSummaryTipStaggerSeconds(float delay) =>
        Mathf.Clamp(delay, SummaryTipStaggerMinSeconds, SummaryTipStaggerMaxSeconds);

    /// <summary>Tip reveal starts after ignition settle + buffer (no overlap with star pops).</summary>
    public static float SummaryTipRevealFromIgnition(float initialDelay, float delayBetweenStars, float popDuration, int stars) =>
        ClampSummaryTipRevealSeconds(
            ContinueGateDelayFromIgnition(initialDelay, delayBetweenStars, popDuration, stars)
            + SummaryTipRevealBufferSeconds);

    /// <summary>0-based level indices that use KEEP GOING CTAs (L1–L4). Aligns with first-session energy without owning onboarding tips.</summary>
    public const int EarlyCampaignKeepGoingCount = 4;

    public static bool IsEarlyCampaignKeepGoing(int levelIndex) =>
        levelIndex >= 0 && levelIndex < EarlyCampaignKeepGoingCount;

    /// <summary>Remaining cards at or below this count read as SO CLOSE near-miss.</summary>
    public const int NearMissRemainingCards = 8;

    /// <summary>Near-miss when cards remain within the SO CLOSE band.</summary>
    public static bool IsNearMiss(int remaining) =>
        remaining > 0 && remaining <= NearMissRemainingCards;

    public static int RemainingCards(int totalCards, int completedCards)
    {
        if (totalCards <= 0) return 0;
        return Mathf.Max(0, totalCards - completedCards);
    }

    /// <summary>Fallback coins needed before lose guidance mentions ability spend (overridden by AbilitySystem.chargeCost when present).</summary>
    public const int AbilityAffordCoinThreshold = 5;

    public static bool CanAffordAbility(int coins, int cost) =>
        coins >= Mathf.Max(1, cost);

    /// <summary>Saga map levels per constellation page (matches CelestialSagaMap).</summary>
    public const int SagaLevelsPerPage = 10;

    /// <summary>Panel names cleared on map egress (celebration flow owns overlay teardown).</summary>
    public const string JournalPanelName = "JournalPanel";
    public const string LevelSelectPanelName = "LevelSelectPanel";

    /// <summary>Victory / lose panel child names for FindDeep.</summary>
    public const string VictoryTitleName = "VictoryText";
    public const string StarRatingTextName = "StarRatingText";
    public const string MoveCountTextName = "MoveCountText";
    public const string CoinsEarnedTextName = "CoinsEarnedText";
    public const string NextLevelButtonName = "NextLevelButton";
    public const string PlayAgainButtonName = "PlayAgainButton";
    public const string LoseTitleTextName = "TitleText";
    public const string LoseSubtextName = "Subtext";
    public const string RestartButtonName = "RestartButton";
    public const string MenuButtonName = "MenuButton";
    public const string ButtonContainerPrefix = "ButtonContainer/";

    /// <summary>Default max length for Next CTA short titles.</summary>
    public const int ShortLevelTitleMaxLen = 22;

    /// <summary>Shared dim alpha while continue/restart CTAs are gated.</summary>
    public const float GateDimAlpha = 0.45f;

    /// <summary>Brief beat before lose Restart accepts input.</summary>
    public const float LoseRestartGateSeconds = 0.45f;
    public const float LoseRestartGateMinSeconds = 0.2f;
    public const float LoseRestartGateMaxSeconds = 1.25f;

    public const float ContinueGateMinSeconds = 0.2f;
    public const float ContinueGateMaxSeconds = 2.5f;
    public const float ContinueGateFallbackSeconds = 0.35f;
    /// <summary>Tip reveal may run slightly past continue-gate max (settle + buffer).</summary>
    public const float SummaryTipRevealMaxSeconds = 2.8f;

    public static float ClampContinueGateSeconds(float delay) =>
        Mathf.Clamp(delay, ContinueGateMinSeconds, ContinueGateMaxSeconds);

    public static float ClampSummaryTipRevealSeconds(float delay) =>
        Mathf.Clamp(delay, ContinueGateMinSeconds, SummaryTipRevealMaxSeconds);

    public static float ClampLoseRestartGateSeconds(float delay) =>
        Mathf.Clamp(delay, LoseRestartGateMinSeconds, LoseRestartGateMaxSeconds);

    /// <summary>
    /// Continue-gate delay from star ignition timing (scaled time; matches VictoryStarIgnition).
    /// VictoryStarIgnition always iterates MaxStars icon slots (not earned count), so under-perfect
    /// clears still wait the full icon loop — using earned stars here caused tip/CTA wake during
    /// remaining inactive-slot delays (tip vs ignition overlap).
    /// </summary>
    public static float ContinueGateDelayFromIgnition(float initialDelay, float delayBetweenStars, float popDuration, int stars)
    {
        // stars kept for call-site clarity; delay follows the MaxStars icon loop (see above)
        _ = stars;
        return ClampContinueGateSeconds(
            initialDelay
            + delayBetweenStars * MaxStars
            + popDuration * IgnitionPopSettleFactor);
    }
    /// <summary>Extra settle after the ignition icon loop before continue undims; tips add SummaryTipRevealBufferSeconds on top.</summary>
    public const float IgnitionPopSettleFactor = 0.65f;
    /// <summary>Fallback delay before Present when CelestialVFXManager has no winSequenceDelay.</summary>
    public const float VictoryPresentDelayFallbackSeconds = 2.0f;

    /// <summary>Minimum spacing between celebration CTA buttons.</summary>
    public const float CtaRowMinSpacing = 24f;

    public const float CtaMinWidthFactor = 0.75f;
    public const float ChaseCtaWidthBump = 24f;
    public const float NearMissRestartWidthBump = 28f;
    /// <summary>FRESH DAILY is longer than FRESH DEAL — extra primary width on Daily near-miss.</summary>
    public const float DailyNearMissRestartWidthBump = 40f;

    public const float NextCtaPreferredWidth = 220f;
    public const float ReplayCtaPreferredWidth = 160f;
    public const float RestartCtaPreferredWidth = 200f;
    public const float MapCtaPreferredWidth = 140f;

    public static float NextCtaWidthForLabel(string label) =>
        NextCtaPreferredWidth + ((!string.IsNullOrEmpty(label) && label.Length > ShortLevelTitleMaxLen) ? ChaseCtaWidthBump : 0f);

    public static float NextCtaChaseWidth => NextCtaPreferredWidth + ChaseCtaWidthBump;

    public static float ReplayCtaWidth(bool chaseInvite) =>
        ReplayCtaPreferredWidth + (chaseInvite ? ChaseCtaWidthBump : 0f);

    public static float RestartCtaWidth(bool nearMiss, bool isDaily = false) =>
        RestartCtaPreferredWidth
        + (nearMiss
            ? (isDaily ? DailyNearMissRestartWidthBump : NearMissRestartWidthBump)
            : 0f);
    public const float NextCtaFlexibleWidth = 1.15f;
    public const float ReplayCtaFlexibleWidth = 1f;
    public const float RestartCtaFlexibleWidth = 1.15f;
    public const float MapCtaFlexibleWidth = 1f;

    public const float TitleMinWidth = 640f;
    public const float TitleMinHeight = 70f;
    public const float StarSummaryMinWidth = 560f;
    public const float StarSummaryMinHeight = 130f;
    public const float StarSummaryFallbackY = -56f;
    public const float MoveReadoutMinWidth = 560f;
    public const float MoveReadoutMinHeight = 40f;
    public const float SubtextMinWidth = 560f;
    public const float SubtextMinHeight = 90f;

    public const float TitleFontSizeMin = 28f;
    public const float TitleFontSizeMax = 60f;
    public const float LoseTitleFontSizeMin = 26f;
    public const float LoseTitleFontSizeMax = 48f;
    public const float SummaryFontSizeMin = 18f;
    public const float SummaryFontSizeMax = 32f;
    public const float MoveFontSizeMin = 16f;
    public const float MoveFontSizeMax = 35f;
    public const float SubtextFontSizeMin = 16f;
    public const float SubtextFontSizeMax = 28f;
    public const float CtaFontSizeMin = 14f;
    public const float CtaFontSizeMax = 28f;
    public const float TitleCharacterSpacing = 4f;
    public const float SummaryLineSpacing = 8f;
    public const float SubtextLineSpacing = 6f;
    public const int SubtextMaxVisibleLines = 5;
    /// <summary>Near-miss lose guidance is denser (lead + salvage + nudge) — allow one more line.</summary>
    public const int SubtextMaxVisibleLinesNearMiss = 6;

    public static readonly Color CtaPrimaryColor = new Color(1f, 0.95f, 0.75f, 1f);
    public static readonly Color CtaSecondaryColor = new Color(0.78f, 0.82f, 0.9f, 0.92f);
    public static readonly Color CtaChaseColor = new Color(1f, 0.88f, 0.55f, 1f);
    public static readonly Color LoseCtaPrimaryColor = new Color(1f, 0.92f, 0.78f, 1f);
    public static readonly Color LoseCtaSecondaryColor = new Color(0.75f, 0.8f, 0.9f, 0.9f);
    public static readonly Color TitleDefaultColor = Color.white;
    /// <summary>When CHASE DAILY is primary, TO THE MAP reads quieter as egress.</summary>
    public const float DailyMapSecondaryAlpha = 0.68f;
    /// <summary>Campaign secondary replay (no chase) sits under NEXT / TO THE MAP.</summary>
    public const float CampaignReplaySecondaryAlpha = 0.78f;
    /// <summary>Campaign under-perfect: CHASE STARS is an invite, not the primary (NEXT stays louder).</summary>
    public const float CampaignChaseInviteAlpha = 0.88f;
    /// <summary>Near-miss lose: MAP egress quieter under FRESH DEAL.</summary>
    public const float NearMissMapSecondaryAlpha = 0.68f;

    public static Color WithLabelAlpha(Color color, float alpha)
    {
        color.a = Mathf.Clamp01(alpha);
        return color;
    }

    public static Color ContinueCtaColor(bool finaleChaseMap, bool dailyChasePrimary) =>
        finaleChaseMap ? CtaChaseColor
        : (dailyChasePrimary ? WithLabelAlpha(CtaSecondaryColor, DailyMapSecondaryAlpha) : CtaPrimaryColor);

    /// <summary>
    /// Daily chase primary → full chase gold; finale map chase → replay quiet under CHASE ON MAP;
    /// campaign invite → soft chase under NEXT; else muted secondary.
    /// </summary>
    public static Color ReplayCtaColor(bool inviteStarChase, bool dailyChasePrimary, bool finaleChaseMap = false) =>
        dailyChasePrimary ? CtaChaseColor
        : finaleChaseMap ? WithLabelAlpha(CtaSecondaryColor, CampaignReplaySecondaryAlpha)
        : inviteStarChase ? WithLabelAlpha(CtaChaseColor, CampaignChaseInviteAlpha)
        : WithLabelAlpha(CtaSecondaryColor, CampaignReplaySecondaryAlpha);

    public static Color LoseMapCtaColor(bool nearMiss) =>
        nearMiss
            ? WithLabelAlpha(LoseCtaSecondaryColor, NearMissMapSecondaryAlpha)
            : LoseCtaSecondaryColor;

    public static Color LoseRestartCtaColor(bool nearMiss) =>
        nearMiss ? CtaChaseColor : LoseCtaPrimaryColor;

    public static Color LoseTitleColor(bool nearMiss) =>
        nearMiss ? CtaChaseColor : TitleDefaultColor;

    public static Color VictoryHeadlineColor(int stars) =>
        IsPerfectStars(stars) ? CtaPrimaryColor : CtaChaseColor;
    /// <summary>HUD flash when move count drops a star band (pairs with chase CTA gold).</summary>
    public static readonly Color StarBandDropFlashColor = CtaChaseColor;
    public const float StarBandDropFlashSeconds = 0.3f;
    public const float StarBandDropFlashScale = 1.2f;
    /// <summary>Soft HUD pulse when Undo/ability dismisses lose and returns to play (flow only — no VFX).</summary>
    public static readonly Color ResumeFromLoseHudFlashColor = CtaChaseColor;
    public const float ResumeFromLoseHudFlashSeconds = 0.18f;
    public const float ResumeFromLoseHudFlashScale = 1.1f;
    #endregion

    #region Copy — headlines, grades, CTAs, summary beats, lose guidance
    // Vocabulary atoms below compose CTAs, headlines, and tips — prefer extending atoms over new literals.
    public static string SummarySeparator => "  ·  ";
    /// <summary>Compact middle-dot separator for CTAs and best-line suffixes (tighter than SummarySeparator).</summary>
    public static string CtaDotSeparator => " · ";
    /// <summary>Em dash beat separator for summary tips (best remains, finale, matched climb).</summary>
    public static string EmDashSeparator => " — ";
    /// <summary>Slash separator for lose guidance CTA pairs (Fresh Deal / MAP).</summary>
    public static string SlashSeparator => " / ";
    public static string ListComma => ", ";
    public static string SentencePeriod => ".";
    public static string OrWord => "or";
    public static string OrTipWord => OrWord + " ";
    public static string AndWord => "and";
    public static string AndTipWord => AndWord + " ";
    /// <summary>Paren wrappers for tip CTA echoes e.g. (CHASE ON MAP).</summary>
    public static string TipParenOpen => " (";
    public static string TipParenClose => ")";

    public static string DailyWord => "DAILY";
    public static string DailyTitle => TitleCaseWord(DailyWord);
    public static string DailyTipWord => DailyWord.ToLowerInvariant();
    public static string ApexWord => "APEX";
    public static string ApexTitle => TitleCaseWord(ApexWord);
    public static string ApexTipWord => ApexWord.ToLowerInvariant();
    public static string SagaWord => "SAGA";
    public static string SagaTitle => TitleCaseWord(SagaWord);
    public static string SagaTipWord => SagaWord.ToLowerInvariant();
    public static string PerfectWord => "PERFECT";
    public static string ClearedWord => "CLEARED";
    public static string SurvivedWord => "SURVIVED";
    public static string AlignedWord => "ALIGNED";
    public static string MasteredWord => "MASTERED";
    public static string ChartedWord => "CHARTED";
    public static string AlignmentWord => "ALIGNMENT";
    public static string CompleteWord => "COMPLETE";
    public static string VoyageWord => "Voyage";
    public static string ConstellationWord => "Constellation";
    public static string ConstellationTipWord => ConstellationWord.ToLowerInvariant();
    /// <summary>Title-case companions for summary grades (pairs with ALL CAPS headline words).</summary>
    public static string PerfectTitle => TitleCaseWord(PerfectWord);
    public static string SurvivedTitle => TitleCaseWord(SurvivedWord);
    public static string ClearedTitle => TitleCaseWord(ClearedWord);
    public static string AlignedTitle => TitleCaseWord(AlignedWord);
    public static string MasteredTitle => TitleCaseWord(MasteredWord);
    public static string ChartedTitle => TitleCaseWord(ChartedWord);
    public static string AlignmentTitle => TitleCaseWord(AlignmentWord);
    public static string AlignmentTipWord => AlignmentWord.ToLowerInvariant();
    public static string CompleteTitle => TitleCaseWord(CompleteWord);
    /// <summary>Sentence-case tip verbs from headline grade atoms.</summary>
    public static string PerfectTipVerb => PerfectWord.ToLowerInvariant();
    public static string ClearedTipVerb => ClearedWord.ToLowerInvariant();
    public static string MasteredTipVerb => MasteredWord.ToLowerInvariant();
    public static string ChartedTipVerb => ChartedWord.ToLowerInvariant();
    public static string SurvivedTipVerb => SurvivedWord.ToLowerInvariant();
    public static string AlignedTipVerb => AlignedWord.ToLowerInvariant();
    public static string CompleteTipVerb => CompleteWord.ToLowerInvariant();
    public static string HeadlineDailyPerfect => DailyWord + " " + PerfectWord;
    public static string DailyPerfectTipSentence => DailyTipWord + " " + PerfectTipVerb;
    public static string HeadlineDailyCleared => DailyWord + " " + ClearedWord;
    public static string DailyClearedTipSentence => DailyTipWord + " " + ClearedTipVerb;
    public static string HeadlineDailySurvived => DailyWord + " " + SurvivedWord;
    public static string DailySurvivedTipSentence => DailyTipWord + " " + SurvivedTipVerb;
    public static string HeadlineApexAligned => ApexWord + " " + AlignedWord;
    public static string ApexAlignedTipSentence => ApexTipWord + " " + AlignedTipVerb;
    public static string HeadlineApexCleared => ApexWord + " " + ClearedWord;
    public static string ApexClearedTipSentence => ApexTipWord + " " + ClearedTipVerb;
    public static string HeadlineApexSurvived => ApexWord + " " + SurvivedWord;
    public static string ApexSurvivedTipSentence => ApexTipWord + " " + SurvivedTipVerb;
    public static string HeadlineSagaMastered => SagaWord + " " + MasteredWord;
    public static string SagaMasteredTipSentence => SagaTipWord + " " + MasteredTipVerb;
    public static string HeadlineSagaComplete => SagaWord + " " + ChartedWord;
    public static string SagaChartedTipSentence => SagaTipWord + " " + ChartedTipVerb;
    public static string HeadlinePerfectAlignment => PerfectWord + " " + AlignmentWord;
    public static string PerfectAlignmentTipSentence => PerfectTipVerb + " " + AlignmentTipWord;
    public static string HeadlineConstellationCleared => ConstellationCtaWord + " " + ClearedWord;
    public static string ConstellationClearedTipSentence => ConstellationTipWord + " " + ClearedTipVerb;
    public static string VoyageCtaWord => VoyageWord.ToUpperInvariant();
    public static string HeadlineVoyageComplete => VoyageCtaWord + " " + CompleteWord;
    public static string VoyageCompleteTipSentence => VoyageTipWord + " " + CompleteTipVerb;

    /// <summary>
    /// Headline priority: daily → apex → saga finale → campaign grade by stars.
    /// </summary>
    public static string VictoryHeadline(int stars, bool isDaily, bool isBoss, bool hasNext)
    {
        if (isDaily)
            return IsPerfectStars(stars) ? HeadlineDailyPerfect : (IsTwoStarClear(stars) ? HeadlineDailyCleared : HeadlineDailySurvived);
        if (isBoss)
            return IsPerfectStars(stars) ? HeadlineApexAligned : (IsTwoStarClear(stars) ? HeadlineApexCleared : HeadlineApexSurvived);
        if (!hasNext)
            return IsPerfectStars(stars) ? HeadlineSagaMastered : HeadlineSagaComplete;
        return IsPerfectStars(stars)
            ? HeadlinePerfectAlignment
            : (IsTwoStarClear(stars) ? HeadlineConstellationCleared : HeadlineVoyageComplete);
    }

    public static string ClearWord => "clear";
    public static string ClearGradeWord => ClearWord;
    public static string StrongWord => "Strong";
    public static string StrongGradeWord => StrongWord;
    public static string GradePerfect => PerfectTitle + " " + ClearGradeWord;
    public static string PerfectClearTipSentence => GradePerfect;
    public static string GradeStrong => StrongGradeWord + " " + ClearGradeWord;
    public static string StrongClearTipSentence => GradeStrong;
    public static string ClearTitle => TitleCaseWord(ClearGradeWord);
    public static string GradeCleared => ClearTitle;
    public static string GradeComplete => CompleteTitle;
    // Grade* stay sentence-case for summary rows; PerfectWord/ClearedWord stay ALL CAPS for headlines.

    public static string StarGrade(int stars)
    {
        if (IsPerfectStars(stars)) return GradePerfect;
        if (IsTwoStarClear(stars)) return GradeStrong;
        if (IsOneStarClear(stars)) return GradeCleared;
        return GradeComplete;
    }

    public static string AstralWord => "Astral";
    public static string CoinTipWord => "coin";
    public static string AstralCoinWord => AstralWord + " " + CoinTipWord;
    public static string AstralCoinsWord => AstralWord + " " + CoinTipWord + "s";
    public static string PlusAwardGlyph => "+";
    public static string CoinSingular => PlusAwardGlyph + "1 " + AstralCoinWord;
    public static string CoinsPluralFormat => PlusAwardGlyph + "{0} " + AstralCoinsWord;

    public static bool HasCoinAward(int coinsEarned) => coinsEarned > 0;

    public static bool IsSingularCoin(int coinsEarned) => coinsEarned == 1;

    /// <summary>Coin award line; null when none earned so summary can omit the slot.</summary>
    public static string CoinsLine(int coinsEarned)
    {
        if (!HasCoinAward(coinsEarned)) return null;
        return IsSingularCoin(coinsEarned) ? CoinSingular : string.Format(CoinsPluralFormat, coinsEarned);
    }

    /// <summary>Grade row: glyphs + grade, optionally · coins when earned.</summary>
    /// <param name="includeCoins">False when a separate CoinsEarned readout owns the award line.</param>
    public static string GradeSummaryLine(int stars, int coinsEarned, bool includeCoins = true)
    {
        string grade = $"{StarGlyphs(stars)}  {StarGrade(stars)}";
        if (!includeCoins || !HasCoinAward(coinsEarned)) return grade;
        string coins = CoinsLine(coinsEarned);
        return string.IsNullOrEmpty(coins) ? grade : grade + SummarySeparator + coins;
    }

    public static string MoveWord => "MOVE";
    public static string MovesWord => MoveWord + "S";
    /// <summary>Title-case Moves for threshold tips (pairs with MOVES readout).</summary>
    public static string MovesTitle => TitleCaseWord(MovesWord);
    public static string MovesTipWord => MovesWord.ToLowerInvariant();
    public static string ReadoutColon => ": ";
    public static string MoveFormatFallback => MovesWord + ReadoutColon + "{0}";

    public const char StarFilledGlyph = '★';
    public const char StarEmptyGlyph = '☆';
    public const char LessEqualGlyph = '≤';
    /// <summary>Paren cap e.g. (≤ 12) for threshold and lose star-nudge tips.</summary>
    public static string LessEqualCap(int moves) => TipParenOpen + LessEqualGlyph + " " + moves + TipParenClose;

    public static string MoveFormat(int threeStarMoves, int twoStarMoves)
    {
        NormalizeStarBands(ref threeStarMoves, ref twoStarMoves);
        return $"{MovesWord}{ReadoutColon}{{0}}{SummarySeparator}{MaxStars}{StarFilledGlyph} {LessEqualGlyph}{threeStarMoves}{SummarySeparator}{TwoStarCount}{StarFilledGlyph} {LessEqualGlyph}{twoStarMoves}";
    }

    public static string StarGlyphs(int stars)
    {
        stars = ClampStars(stars);
        return new string(StarFilledGlyph, stars) + new string(StarEmptyGlyph, MaxStars - stars);
    }

    public static string ClaimedWord => "claimed";
    public static string BestWord => "best";
    public static string MatchedWord => "Matched";
    public static string RemainsWord => "remains";
    public static string MoreTipWord => MoreCtaWord.ToLowerInvariant();
    public static string FirstWord => "First";
    public static string NewWord => "New";
    public static string YourWord => "your";
    public static string YourTipWord => YourWord;
    public static string FirstClearPrefix => FirstWord + " " + ClearGradeWord + EmDashSeparator;
    public static string FirstClearSuffix => " " + ClaimedWord;
    public static string MatchedBestLine => MatchedWord + " " + YourTipWord + " " + BestWord;
    public static string MatchedBestClimbLine => MatchedBestLine + EmDashSeparator + ChaseTipVerb + " " + MoreTipWord + " " + StarFilledGlyph;

    public static string BestTitle => TitleCaseWord(BestWord);
    public static string WasWord => "was";
    public static string WasTipWord => WasWord;
    public static string NewBestPrefix => NewWord + " " + BestWord + CtaDotSeparator + WasTipWord + " ";
    public static string BestRemainsPrefix => BestTitle + " " + RemainsWord + " ";
    public static string BestRemainsSuffix => EmDashSeparator + ChaseTipVerb + " " + StarFilledGlyph;
    public static string NewBestSuffix => CtaDotSeparator + ChaseTipVerb + " " + MoreTipWord + " " + StarFilledGlyph;

    /// <summary>Legacy single-glyph first-clear string; prefer BestLine for star count.</summary>
    public static string FirstClearLine => FirstClearPrefix + StarFilledGlyph + FirstClearSuffix;

    /// <summary>
    /// Personal-best beat: first clear → new best (+ chase more if under-perfect) → matched → remains.
    /// Optional earlyCampaign appends KEEP GOING energy on first clear.
    /// </summary>
    public static string BestLine(int stars, int previousBestStars, int levelIndex = -1)
    {
        if (IsFirstClear(previousBestStars, stars))
        {
            string line = FirstClearPrefix + StarGlyphs(stars) + FirstClearSuffix;
            if (IsEarlyCampaignKeepGoing(levelIndex))
                line += EmDashSeparator + KeepGoingTipSentence;
            return line;
        }
        if (IsNewPersonalBest(stars, previousBestStars))
            return NewBestPrefix + StarGlyphs(previousBestStars)
                + (InvitesStarChase(stars) ? NewBestSuffix : "");
        if (IsMatchedBest(stars, previousBestStars))
            return InvitesStarChase(stars) ? MatchedBestClimbLine : MatchedBestLine;
        if (IsBelowBest(stars, previousBestStars))
            return BestRemainsPrefix + StarGlyphs(previousBestStars) + BestRemainsSuffix;
        return null;
    }

    /// <summary>Under-perfect clear invites CHASE STARS / CHASE DAILY replay emphasis.</summary>
    public static bool InvitesStarChase(int stars) => stars < MaxStars;

    public static bool IsPerfectStars(int stars) => !InvitesStarChase(stars);

    public static bool IsTwoStarClear(int stars) => stars == TwoStarCount;

    public static bool IsOneStarClear(int stars) => stars == OneStarCount;

    /// <summary>No prior star save for this voyage node.</summary>
    public static bool IsUnchartedVoyage(int previousBestStars) => previousBestStars <= 0;

    /// <summary>First clear of a voyage node (no prior star save).</summary>
    public static bool IsFirstClear(int previousBestStars, int stars) =>
        IsUnchartedVoyage(previousBestStars) && stars > 0;

    public static bool IsNewPersonalBest(int stars, int previousBestStars) =>
        stars > previousBestStars;

    public static bool IsMatchedBest(int stars, int previousBestStars) =>
        stars == previousBestStars && stars > 0;

    public static bool IsBelowBest(int stars, int previousBestStars) =>
        stars < previousBestStars;

    /// <summary>Daily ArcHive levels use a negative level index.</summary>
    public static bool IsDailyLevel(int levelIndex) => levelIndex < 0;

    /// <summary>Campaign has a next voyage node (not daily).</summary>
    public static bool IsCampaignAdvance(bool hasNext, bool isDaily) => hasNext && !isDaily;

    /// <summary>Campaign saga end (not daily, no next voyage).</summary>
    public static bool IsSagaFinale(bool hasNext, bool isDaily) => !hasNext && !isDaily;

    /// <summary>Under-perfect daily or finale: chase-primary continue (CHASE DAILY / CHASE ON MAP) — skip settle gate.</summary>
    public static bool IsChasePrimaryContinue(bool isDaily, bool hasNext, int stars) =>
        InvitesStarChase(stars) && (isDaily || !hasNext);

    public static bool ShouldGateContinue(bool isDaily, bool hasNext, int stars) =>
        !IsChasePrimaryContinue(isDaily, hasNext, stars);

    /// <summary>Default lose gates Restart; SO CLOSE / FRESH DEAL stays ready.</summary>
    public static bool ShouldGateLoseRestart(bool nearMiss) => !nearMiss;

    public static bool IsDailyChasePrimary(bool isDaily, int stars) =>
        isDaily && InvitesStarChase(stars);

    public static bool IsFinaleChaseMap(bool hasNext, bool isDaily, int stars) =>
        IsSagaFinale(hasNext, isDaily) && InvitesStarChase(stars);

    /// <summary>
    /// Continue CTA priority: daily map → finale map → leave apex → approach apex →
    /// nameless next → early KEEP GOING → ONWARD/NEXT + short title.
    /// </summary>
    public static bool HasNextShortName(string nextShortName) => !string.IsNullOrEmpty(nextShortName);

    public static string ContinueLabel(bool isDaily, bool isBoss, bool hasNext, int stars, string nextShortName, int levelIndex = 0, bool nextIsBoss = false)
    {
        if (isDaily) return DailyContinueLabel;
        // Finale: perfect → VIEW THE MAP; under-perfect → CHASE ON MAP
        if (!hasNext) return FinaleContinueLabel(stars);
        // Leaving an apex node opens the next constellation page
        if (isBoss)
            return BossLeaveContinueLabel(nextShortName);
        // Approaching an apex node
        if (nextIsBoss)
            return BossApproachContinueLabel(nextShortName);
        if (!HasNextShortName(nextShortName)) return NamelessAdvanceContinueLabel;
        return NamedAdvanceContinueLabel(stars, nextShortName, levelIndex);
    }

    public static string NamelessAdvanceContinueLabel => NextVoyageLabel;

    public static string AdvanceContinuePrefix(int stars) =>
        InvitesStarChase(stars) ? NextPrefix : OnwardPrefix;

    /// <summary>Early campaign KEEP GOING · name; else ONWARD/NEXT · name.</summary>
    public static string NamedAdvanceContinueLabel(int stars, string nextShortName, int levelIndex) =>
        IsEarlyCampaignKeepGoing(levelIndex)
            ? KeepGoingPrefix + nextShortName
            : AdvanceContinuePrefix(stars) + nextShortName;

    public static string DailyContinueLabel => ToTheMapLabel;

    public static string FinaleContinueLabel(int stars) =>
        InvitesStarChase(stars) ? ChaseMapLabel : SagaChartedMapLabel;

    public static string BossLeaveContinueLabel(string nextShortName) =>
        HasNextShortName(nextShortName) ? NextConstellationPrefix + nextShortName : NextConstellationLabel;

    public static string BossApproachContinueLabel(string nextShortName) =>
        HasNextShortName(nextShortName) ? NextApexPrefix + nextShortName : NextApexLabel;

    public static string ChaseLabel => "CHASE";
    /// <summary>Sentence-case chase verb for summary tips (pairs with ChaseLabel CTAs).</summary>
    public static string ChaseTipVerb => ChaseLabel.ToLowerInvariant();
    public static string ReplayWord => "REPLAY";
    public static string ReplayLabelDefault => ReplayWord;
    public static string ReplayTipWord => TitleCaseWord(ReplayWord);
    public static string ReplayDailyLabel => ReplayLabelDefault + " " + DailyWord;
    public static string ReplayDailyTipSentence => ReplayTipWord + " " + DailyTipWord;
    public static string ChaseDailyLabel => ChaseLabel + " " + DailyWord;
    public static string ChaseDailyTipSentence => ChaseTipVerb + " " + DailyTipWord;
    public static string StarsCtaWord => "STARS";
    public static string StarsTipWord => StarsCtaWord.ToLowerInvariant();
    public static string ChaseStarsLabel => ChaseLabel + " " + StarsCtaWord;

    /// <summary>
    /// Replay CTA: daily under-perfect → CHASE DAILY; campaign under-best → CHASE STARS; else REPLAY/REPLAY DAILY.
    /// </summary>
    public static string DailyReplayLabel(int stars) =>
        InvitesStarChase(stars) ? ChaseDailyLabel : ReplayDailyLabel;

    public static string CampaignReplayLabel(int stars, int previousBestStars) =>
        InvitesStarChase(stars) || IsBelowBest(stars, previousBestStars) ? ChaseStarsLabel : ReplayLabelDefault;

    public static string ReplayLabel(bool isDaily, int stars, int previousBestStars) =>
        isDaily ? DailyReplayLabel(stars) : CampaignReplayLabel(stars, previousBestStars);

    public static string MoveTipWord => MoveWord.ToLowerInvariant();
    public static string ShaveWord => "shave";
    public static string ShaveTipVerb => ShaveWord;
    public static string ForWord => "for";
    public static string ForTipWord => ForWord;
    public static string BandWord => "band";
    public static string BandTipWord => BandWord;
    public static string EdgeWord => "edge";
    public static string EdgeTipWord => EdgeWord;
    public static string OfWord => "of";
    public static string OfTipWord => OfWord;
    public static string EdgeTipPhrase => OnTipWord + TheTipWord + " " + EdgeTipWord + " " + OfTipWord;
    public static string ThresholdTwoStarBand(int moves) =>
        $"{MovesTitle} {moves}{SummarySeparator}{TwoStarCount}{StarFilledGlyph} {BandTipWord}";
    public static string ThresholdShaveOneForThree(int moves) =>
        $"{MovesTitle} {moves}{SummarySeparator}{ShaveTipVerb} 1 {MoveTipWord} {ForTipWord} {StarGlyphs(MaxStars)}";
    public static string ThresholdShaveForThree(int moves, int shave, int threeStarMoves) =>
        $"{MovesTitle} {moves}{SummarySeparator}{ShaveTipVerb} {shave} {MovesTipWord} {ForTipWord} {StarGlyphs(MaxStars)}" + LessEqualCap(threeStarMoves);
    public static string ThresholdEdgeOfTwo(int moves, int twoStarMoves) =>
        $"{MovesTitle} {moves}{SummarySeparator}{EdgeTipPhrase} {TwoStarCount}{StarFilledGlyph}" + LessEqualCap(twoStarMoves);
    public static string ThresholdShaveOneForTwo(int moves) =>
        $"{MovesTitle} {moves}{SummarySeparator}{ShaveTipVerb} 1 {MoveTipWord} {ForTipWord} {StarGlyphs(TwoStarCount)}";
    public static string ThresholdShaveForTwo(int moves, int shave, int twoStarMoves) =>
        $"{MovesTitle} {moves}{SummarySeparator}{ShaveTipVerb} {shave} {MovesTipWord} {ForTipWord} {StarGlyphs(TwoStarCount)}" + LessEqualCap(twoStarMoves);

    /// <summary>
    /// Star-chase tip for under-perfect clears; omitted at MaxStars so unlock/boss/finale can show.
    /// Appends (CHASE DAILY) or (CHASE STARS) so tip pacing lands with the primary chase CTA.
    /// </summary>
    public static string ThresholdHint(int stars, int moves, int threeStarMoves, int twoStarMoves, bool isDaily = false)
    {
        // Perfect clears: omit threshold so unlock/boss/finale beats can show in the cap
        if (!InvitesStarChase(stars))
            return null;

        NormalizeStarBands(ref threeStarMoves, ref twoStarMoves);

        string hint = IsTwoStarClear(stars)
            ? SelectTwoStarThresholdHint(moves, threeStarMoves)
            : SelectOneStarThresholdHint(moves, twoStarMoves);
        if (string.IsNullOrEmpty(hint)) return null;
        string cta = isDaily ? ChaseDailyLabel : ChaseStarsLabel;
        return hint + TipParenOpen + cta + TipParenClose;
    }

    public static bool IsAtOrUnderBand(int shave) => shave <= 0;

    public static bool IsOneMoveShave(int shave) => shave == 1;

    public static string SelectTwoStarThresholdHint(int moves, int threeStarMoves)
    {
        int shave = moves - threeStarMoves;
        if (IsAtOrUnderBand(shave)) return ThresholdTwoStarBand(moves);
        if (IsOneMoveShave(shave)) return ThresholdShaveOneForThree(moves);
        return ThresholdShaveForThree(moves, shave, threeStarMoves);
    }

    public static string SelectOneStarThresholdHint(int moves, int twoStarMoves)
    {
        int shaveTwo = moves - twoStarMoves;
        if (IsAtOrUnderBand(shaveTwo)) return ThresholdEdgeOfTwo(moves, twoStarMoves);
        if (IsOneMoveShave(shaveTwo)) return ThresholdShaveOneForTwo(moves);
        return ThresholdShaveForTwo(moves, shaveTwo, twoStarMoves);
    }

    public static string CardWord => "CARD";
    public static string CardsWord => CardWord + "S";
    public static string CardTipWord => CardWord.ToLowerInvariant();
    public static string CardsTipWord => CardTipWord + "s";
    public static string OneWord => "ONE";
    public static string OneTipWord => OneWord.ToLowerInvariant();
    public static string LeftWord => "LEFT";
    public static string LeftTipWord => LeftWord.ToLowerInvariant();
    public static string NoCtaWord => "NO";
    public static string MoreCtaWord => "MORE";
    public static string NoMorePrefix => NoCtaWord + " " + MoreCtaWord + " ";
    public static string LoseTitleOneCard => OneWord + " " + CardWord + " " + LeftWord;
    public static string OneCardLeftTipSentence => OneTipWord + " " + CardTipWord + " " + LeftTipWord;
    public static string SoWord => "SO";
    public static string SoTipWord => SoWord.ToLowerInvariant();
    public static string CloseWord => "CLOSE";
    public static string CloseTipWord => CloseWord.ToLowerInvariant();
    public static string LoseTitleNearMiss => SoWord + " " + CloseWord;
    public static string SoCloseTipSentence => SoTipWord + " " + CloseTipWord;
    /// <summary>Multi-card near-miss title owns the count (e.g. 3 CARDS LEFT) — clearer than SO CLOSE alone.</summary>
    public static string LoseTitleNearMissCount(int remaining) =>
        remaining + " " + CardsWord + " " + LeftWord;
    public static string LoseTitleDefault => NoMorePrefix + MovesWord;
    public static string NoMoreMovesTipSentence => NoCtaWord.ToLowerInvariant() + " " + MoreTipWord + " " + MovesTipWord;
    // Lose titles stay ALL CAPS like victory headlines for panel hierarchy.
    public static string FreshWord => "FRESH";
    public static string FreshTipWord => FreshWord.ToLowerInvariant();
    public static string DealWord => "DEAL";
    public static string DealTipWord => DealWord.ToLowerInvariant();
    public static string LoseRestartNearMiss => FreshWord + " " + DealWord;
    /// <summary>Daily near-miss primary CTA — pairs with victory CHASE DAILY language.</summary>
    public static string LoseRestartNearMissDaily => FreshWord + " " + DailyWord;
    public static string RestartWord => "RESTART";
    public static string LoseRestartDefault => RestartWord;
    public static string RestartTipWord => TitleCaseWord(RestartWord);
    /// <summary>Sentence-case companions for lose guidance tips (buttons stay ALL CAPS).</summary>
    public static string LoseRestartNearMissSentence => TitleCaseWord(FreshWord) + " " + TitleCaseWord(DealWord);
    public static string LoseRestartNearMissDailySentence => TitleCaseWord(FreshWord) + " " + DailyTitle;
    public static string FreshDealTipSentence => LoseRestartNearMissSentence;
    public static string FreshDailyTipSentence => LoseRestartNearMissDailySentence;
    public static string LoseRestartDefaultSentence => RestartTipWord;

    public static bool IsOneCardNearMiss(bool nearMiss, int remaining) => nearMiss && remaining == 1;
    public static bool IsCountedNearMiss(bool nearMiss, int remaining) => nearMiss && remaining > 1;

    /// <summary>Daily near-miss title prefix so Daily identity is on the headline, not only in subtext.</summary>
    public static string DailyLoseTitlePrefix => DailyWord + CtaDotSeparator;

    /// <summary>
    /// Lose title: 1 card → ONE CARD LEFT; multi near-miss → N CARDS LEFT; else NO MORE MOVES.
    /// Daily near-miss prefixes DAILY · so the headline owns the mode.
    /// </summary>
    public static string LoseTitle(bool nearMiss, int remaining = 0, bool isDaily = false)
    {
        string title;
        if (IsOneCardNearMiss(nearMiss, remaining)) title = LoseTitleOneCard;
        else if (IsCountedNearMiss(nearMiss, remaining)) title = LoseTitleNearMissCount(remaining);
        else title = nearMiss ? LoseTitleNearMiss : LoseTitleDefault;
        if (isDaily && nearMiss) return DailyLoseTitlePrefix + title;
        return title;
    }

    /// <summary>Lose restart CTA: Daily near-miss → FRESH DAILY; near-miss → FRESH DEAL; else RESTART.</summary>
    public static string LoseRestartLabel(bool nearMiss, bool isDaily = false) =>
        nearMiss
            ? (isDaily ? LoseRestartNearMissDaily : LoseRestartNearMiss)
            : LoseRestartDefault;

    public static string LoseRestartNearMissTipSentence(bool isDaily) =>
        isDaily ? FreshDailyTipSentence : FreshDealTipSentence;

    public static string MapLabel => "MAP";
    public static string ToCtaWord => "TO";
    public static string TheCtaWord => "THE";
    public static string ViewCtaWord => "VIEW";
    public static string ToThePrefix => ToCtaWord + " " + TheCtaWord + " ";
    public static string ViewThePrefix => ViewCtaWord + " " + TheCtaWord + " ";

    public static string ToTheMapLabel => ToThePrefix + MapLabel;
    /// <summary>Sentence-case map CTA echo for tips (buttons stay TO THE MAP).</summary>
    public static string ToTheMapTipSentence => TitleCaseWord(ToCtaWord) + " " + TheTipWord + " " + MapTipWord;

    /// <summary>Finale CTA when saga is mastered (pairs with HeadlineSagaMastered).</summary>
    public static string SagaChartedMapLabel => ViewThePrefix + MapLabel;
    public static string ViewTipWord => TitleCaseWord(ViewCtaWord);
    public static string ViewTheMapTipSentence => ViewTipWord + " " + TheTipWord + " " + MapTipWord;

    public static string OnCtaWord => "ON";
    /// <summary>Finale CTA when stars remain (pairs with HeadlineSagaComplete / leftover beat).</summary>
    public static string ChaseMapLabel => ChaseLabel + " " + OnCtaWord + " " + MapLabel;
    public static string ChaseOnMapTipSentence => ChaseTipVerb + " " + OnTipWord.TrimEnd() + " " + MapTipWord;

    public static string KeepCtaWord => "KEEP";
    public static string GoingCtaWord => "GOING";
    public static string KeepGoingLabel => KeepCtaWord + " " + GoingCtaWord;
    /// <summary>Sentence-case echo for summary tips (CTA buttons stay KEEP GOING).</summary>
    public static string KeepGoingTipSentence => TitleCaseWord(KeepCtaWord) + " " + GoingCtaWord.ToLowerInvariant();

    public static string KeepGoingPrefix => KeepGoingLabel + CtaDotSeparator;

    public static string OnwardWord => "ONWARD";
    public static string OnwardLabel => OnwardWord;
    public static string OnwardTipWord => TitleCaseWord(OnwardWord);

    public static string OnwardPrefix => OnwardLabel + CtaDotSeparator;

    public static string NextWord => "NEXT";
    public static string NextLabel => NextWord;
    public static string NextTipWord => TitleCaseWord(NextWord);

    public static string NextPrefix => NextLabel + CtaDotSeparator;

    public static string NextApexLabel => NextPrefix + ApexTitle;
    public static string NextApexTipSentence => NextTipWord + " " + ApexTipWord;

    public static string NextApexPrefix => NextApexLabel + CtaDotSeparator;

    public static string ConstellationCtaWord => ConstellationWord.ToUpperInvariant();
    public static string NextConstellationLabel => NextLabel + " " + ConstellationCtaWord;
    public static string NextConstellationTipSentence => NextTipWord + " " + ConstellationTipWord;

    public static string NextConstellationPrefix => NextConstellationLabel + CtaDotSeparator;

    public static string NextVoyageLabel => NextPrefix + VoyageWord;

    public static string ArchiveWord => "archive";
    public static string StampedWord => "stamped";
    public static string ArchiveStampedPhrase => ArchiveWord + " " + StampedWord + EmDashSeparator;
    public static string DailyArchiveStampLead => DailyTitle + " " + ArchiveStampedPhrase;
    public static string TodayWord => "today";
    public static string TomorrowWord => "tomorrow";
    public static string ReturnWord => "return";
    public static string ReturnTipVerb => ReturnWord;
    public static string OrReturnPhrase => OrTipWord + ReturnTipVerb;
    public static string DailyStampReturnTomorrow => TodayWord + " " + OrReturnPhrase + " " + TomorrowWord;
    public static string DailyStampPerfectPrefix => DailyArchiveStampLead + PerfectTipVerb + " ";
    /// <summary>Under-perfect daily tip: archive stamp + chase invite + today/tomorrow egress.
    /// Threshold hint owns the (CHASE DAILY) CTA paren when both lines show.</summary>
    public static string DailyStampDefault =>
        DailyArchiveStampLead + ChaseDailyTipSentence + " " + DailyStampReturnTomorrow;
    public static string UnlockedWord => "unlocked";
    public static string UnlockedTipWord => UnlockedWord;
    public static string HeadWord => "head";
    public static string HeadTipVerb => HeadWord;
    public static string VoyageTipWord => VoyageWord.ToLowerInvariant();
    public static string MapTipWord => MapLabel.ToLowerInvariant();
    public static string UnlockVoyageLine =>
        NewWord + " " + VoyageTipWord + " " + UnlockedTipWord + EmDashSeparator + HeadTipVerb + " " + ToTipWord + TheTipWord + " " + MapTipWord;
    /// <summary>Shared leftover-star chase tip for finale map + apex CHASE STARS beats.</summary>
    public static string LeftoverWord => "leftover";
    public static string LeftoverTipWord => LeftoverWord;
    public static string EveryWord => "every";
    public static string EveryTipWord => EveryWord;
    public static string LeftoverStarsChaseTip => ChaseTipVerb + " " + LeftoverTipWord + " " + StarFilledGlyph;
    public static string FinalePerfectLine => SagaTitle + " " + MasteredTipVerb + EmDashSeparator + EveryTipWord + " " + StarFilledGlyph + " " + ClaimedWord + EmDashSeparator + ViewTheMapTipSentence;
    public static string FinaleLeftoverStarsLine =>
        SagaTitle + " " + ChartedTipVerb + EmDashSeparator + LeftoverStarsChaseTip + EmDashSeparator
        + ChaseOnMapTipSentence + TipParenOpen + ChaseMapLabel + TipParenClose;
    public static string BossApexMasteredPrefix => ConstellationWord + " " + ApexTipWord + " " + MasteredTipVerb + " ";
    public static string ChaseStarsTipSentence => ChaseTipVerb + " " + StarsTipWord;
    public static string BossApexClearedLine =>
        ApexTitle + " " + ClearedTipVerb + EmDashSeparator + LeftoverStarsChaseTip + EmDashSeparator
        + ChaseStarsTipSentence + TipParenOpen + ChaseStarsLabel + TipParenClose;

    /// <summary>Daily stamp: perfect glyphs vs CHASE DAILY invite.</summary>
    public static string DailyStampLine(int stars) =>
        InvitesStarChase(stars) ? DailyStampDefault : DailyStampPerfectPrefix + StarGlyphs(MaxStars);

    public static string ResolveDailyLine(bool isDaily, int stars) =>
        isDaily ? DailyStampLine(stars) : null;

    public static string UnlockLine(bool hasNext, int previousBestStars) =>
        hasNext && IsUnchartedVoyage(previousBestStars) ? UnlockVoyageLine : null;

    /// <summary>First-clear best beat already signals a new voyage claim; skip UnlockVoyageLine echo.</summary>
    public static string ResolveUnlockLine(bool hasNext, int previousBestStars, int stars) =>
        IsFirstClear(previousBestStars, stars) ? null : UnlockLine(hasNext, previousBestStars);

    /// <summary>Campaign finale beat: perfect → every star claimed; else leftover chase on map.</summary>
    public static string FinaleLine(bool hasNext, bool isDaily, int stars = MaxStars)
    {
        if (!IsSagaFinale(hasNext, isDaily)) return null;
        return InvitesStarChase(stars) ? FinaleLeftoverStarsLine : FinalePerfectLine;
    }

    /// <summary>Mid-saga apex beat: perfect → mastered + NEXT CONSTELLATION; else leftover CHASE STARS.</summary>
    public static string BossClearLine(bool isBoss, int stars) =>
        !isBoss ? null
        : (InvitesStarChase(stars)
            ? BossApexClearedLine
            : BossApexMasteredPrefix + StarGlyphs(MaxStars) + EmDashSeparator + NextConstellationTipSentence);

    /// <summary>Saga-end finale owns leftover/perfect copy; skip apex boss line to avoid double chase.</summary>
    public static string ResolveBossLine(bool isBoss, int stars, string finaleLine) =>
        string.IsNullOrEmpty(finaleLine) ? BossClearLine(isBoss, stars) : null;

    public static string StillWord => "Still";
    public static string StillTipWord => StillWord;
    public static string InsideWord => "inside";
    public static string InsideTipWord => InsideWord;
    public static string TheTipWord => TheCtaWord.ToLowerInvariant();
    public static string LineWord => "line";
    public static string LineTipWord => LineWord;
    public static string ThoseWord => "Those";
    public static string ThoseTipWord => ThoseWord;
    public static string FitWord => "fit";
    public static string FitTipVerb => FitWord;
    /// <summary>Near-miss star nudge: moves already sit in a star band — clearer than "inside the line".</summary>
    public static string LoseStarNudgeLead => " " + ThoseTipWord + " " + MovesTipWord + " " + StillLowerTipWord + " " + FitTipVerb + " ";
    public static string LoseStarNudgeThree(int threeStarMoves) =>
        LoseStarNudgeLead + MaxStars + StarFilledGlyph + LessEqualCap(threeStarMoves) + SentencePeriod;
    public static string LoseStarNudgeTwo(int twoStarMoves) =>
        LoseStarNudgeLead + TwoStarCount + StarFilledGlyph + LessEqualCap(twoStarMoves) + SentencePeriod;

    public static bool IsWithinThreeStarBand(int moves, int threeStarMoves) => moves <= threeStarMoves;

    public static bool IsWithinTwoStarBand(int moves, int twoStarMoves) => moves <= twoStarMoves;

    public static string LoseStarNudge(int moves, int threeStarMoves, int twoStarMoves)
    {
        NormalizeStarBands(ref threeStarMoves, ref twoStarMoves);
        if (IsWithinThreeStarBand(moves, threeStarMoves))
            return LoseStarNudgeThree(threeStarMoves);
        if (IsWithinTwoStarBand(moves, twoStarMoves))
            return LoseStarNudgeTwo(twoStarMoves);
        return "";
    }

    public static string UndoWord => "Undo";
    public static string HitWord => "Hit";
    public static string HitTipVerb => HitWord;
    public static string TapWord => "Tap";
    public static string TapTipVerb => TapWord;
    public static string HudWord => "HUD";
    public static string SalvageWord => "salvage";
    public static string SalvageTipVerb => SalvageWord;
    public static string RewindWord => "rewind";
    public static string RewindTipVerb => RewindWord;
    public static string YouWord => "you";
    public static string YouTipWord => YouWord;
    public static string CanWord => "can";
    public static string CanTipWord => CanWord;
    public static string StillLowerTipWord => StillTipWord.ToLowerInvariant();
    public static string YouCanStillPhrase => YouTipWord + " " + CanTipWord + " " + StillLowerTipWord + " ";
    public static string ThisWord => "this";
    public static string ThisTipWord => ThisWord;
    public static string DealLowerTipWord => DealTipWord;
    /// <summary>Near-miss undo: action-first salvage, with Fresh Deal as the clear fallback.</summary>
    public static string LoseGuidanceUndoNearMiss =>
        TapTipVerb + " " + UndoWord + " " + OnTipWord + TheTipWord + " " + HudWord + EmDashSeparator
        + YouCanStillPhrase + SalvageTipVerb + " " + ThisTipWord + " " + DealLowerTipWord
        + EmDashSeparator + OrTipWord + TakeAPhrase + " " + LoseRestartNearMissSentence
        + TipParenOpen + LoseRestartNearMiss + TipParenClose + SentencePeriod;
    /// <summary>Daily near-miss undo: salvage today's Daily before Fresh Daily (CTA paren).</summary>
    public static string LoseGuidanceUndoNearMissDaily =>
        TapTipVerb + " " + UndoWord + " " + OnTipWord + TheTipWord + " " + HudWord + EmDashSeparator
        + YouCanStillPhrase + SalvageTipVerb + " " + TodaysDailyPhrase
        + EmDashSeparator + OrTipWord + TakeAPhrase + " " + FreshDailyTipSentence
        + TipParenOpen + LoseRestartNearMissDaily + TipParenClose + SentencePeriod;
    public static string IfWord => "if";
    public static string IfTipWord => IfWord;
    public static string NeededWord => "needed";
    public static string NeededTipWord => NeededWord;
    public static string IfNeededPhrase => IfTipWord + " " + NeededTipWord;
    public static string AbilityWord => "ability";
    public static string CoinsTipWord => CoinTipWord + "s";
    public static string SpendWord => "spend";
    public static string SpendTipVerb => SpendWord;
    public static string OnTipWord => OnCtaWord.ToLowerInvariant() + " ";
    public static string AnWord => "an";
    public static string AnTipWord => AnWord;
    public static string AnTipPhrase => AnTipWord + " ";
    public static string OrSpendCoinsOnAbilityPhrase => OrTipWord + SpendTipVerb + " " + CoinsTipWord + " " + OnTipWord + AnTipPhrase + AbilityWord;
    public static string ThenTipWord => "then";
    public static string ThenPhrase => ThenTipWord + " ";
    public static string ToTipWord => ToCtaWord.ToLowerInvariant() + " ";
    public static string LoseGuidanceUndo =>
        UndoWord + " " + ToTipWord + RewindTipVerb + ListComma + OrSpendCoinsOnAbilityPhrase + EmDashSeparator + ThenPhrase + LoseRestartDefaultSentence + " " + OrTipWord + MapLabel + " " + IfNeededPhrase + SentencePeriod;
    public static string ATipWord => "A ";
    public static string ALowerTipWord => ATipWord.Trim().ToLowerInvariant();
    public static string WellWord => "well";
    public static string WellTipWord => WellWord;
    public static string TimedWord => "timed";
    public static string TimedTipWord => TimedWord;
    public static string WellTimedPhrase => WellTipWord + "-" + TimedTipWord + " ";
    public static string MightWord => "might";
    public static string MightTipWord => MightWord;
    public static string MightTipPhrase => MightTipWord + " ";
    public static string WellTimedAbilityMightPhrase => ATipWord + WellTimedPhrase + AbilityWord + " " + MightTipPhrase;
    public static string FinishWord => "finish";
    public static string FinishTipVerb => FinishWord;
    public static string FinishTipPhrase => FinishTipVerb + " ";
    public static string ItWord => "it";
    public static string ItTipWord => ItWord;
    public static string FinishItPhrase => FinishTipPhrase + ItTipWord;
    public static string WellTimedAbilityLead => WellTimedAbilityMightPhrase + FinishItPhrase;
    public static string TakeWord => "take";
    public static string TakeTipVerb => TakeWord;
    public static string TakeTipPhrase => TakeTipVerb + " ";
    public static string TakeAPhrase => TakeTipPhrase + ALowerTipWord;
    public static string LastWord => "last";
    public static string LastTipWord => LastWord;
    public static string CardsLowerTipWord => CardsTipWord;
    public static string FinishTheLastCardsPhrase => FinishTipPhrase + TheTipWord + " " + LastTipWord + " " + CardsLowerTipWord;
    /// <summary>Near-miss ability: finish the last cards — or Fresh Deal / MAP.</summary>
    public static string LoseGuidanceAbilityNearMiss =>
        WellTimedAbilityMightPhrase + FinishTheLastCardsPhrase + EmDashSeparator
        + OrTipWord + TakeAPhrase + " " + LoseRestartNearMissSentence
        + TipParenOpen + LoseRestartNearMiss + TipParenClose
        + SlashSeparator + MapLabel + SentencePeriod;
    /// <summary>Daily near-miss ability: finish today's Daily — or Fresh Daily / MAP.</summary>
    public static string LoseGuidanceAbilityNearMissDaily =>
        WellTimedAbilityMightPhrase + FinishTipPhrase + TodaysDailyPhrase + EmDashSeparator
        + OrTipWord + TakeAPhrase + " " + FreshDailyTipSentence
        + TipParenOpen + LoseRestartNearMissDaily + TipParenClose
        + SlashSeparator + MapLabel + SentencePeriod;
    public static string SightAbilityWord => "Sight";
    public static string AbilityAstralSight => AstralWord + " " + SightAbilityWord;
    public static string GravitationalAbilityWord => "Gravitational";
    public static string PullAbilityWord => "Pull";
    public static string AbilityGravitationalPull => GravitationalAbilityWord + " " + PullAbilityWord;
    public static string NebulaWord => "Nebula";
    public static string AbilityNebula => NebulaWord;
    public static string SpendCoinsOnPhrase => TitleCaseWord(SpendTipVerb) + " " + CoinsTipWord + " " + OnTipWord;
    public static string LoseGuidanceAbility =>
        SpendCoinsOnPhrase + AbilityAstralSight + ListComma + AbilityGravitationalPull + ListComma + OrTipWord + AbilityNebula + EmDashSeparator + OrTipWord + LoseRestartDefaultSentence + SlashSeparator + MapLabel + SentencePeriod;
    public static string OutWord => "Out";
    public static string OutTipWord => OutWord;
    public static string OutOfPhrase => OutTipWord + " " + OfTipWord + " ";
    public static string NewTipWord => NewWord.ToLowerInvariant();
    public static string ForANewPhrase => ForTipWord + " " + ALowerTipWord + " " + NewTipWord + " ";
    public static string OpenWord => "open";
    public static string OpenTipVerb => OpenWord;
    public static string OpenTipPhrase => OpenTipVerb + " ";
    public static string LeaveWord => "leave";
    public static string LeaveTipVerb => LeaveWord;
    public static string ToLeavePhrase => ToTipWord.TrimEnd() + " " + LeaveTipVerb;
    public static string LevelTipWord => LevelTitleWord.ToLowerInvariant();
    public static string EarnWord => "earn";
    public static string EarnTipVerb => EarnWord;
    public static string EarnAbilityCoinsPhrase =>
        ALowerTipWord + " " + LevelTipWord + " " + ToTipWord + EarnTipVerb + " " + AbilityWord + " " + CoinsTipWord;
    public static string LoseGuidanceDefault =>
        OutOfPhrase + MovesTipWord + SentencePeriod + " " + LoseRestartDefaultSentence + " " + ForANewPhrase + DealTipWord + ListComma + OpenTipPhrase + MapLabel + " " + ToLeavePhrase + ListComma + OrTipWord + ClearGradeWord + " " + EarnAbilityCoinsPhrase + SentencePeriod;

    public static string WereWord => "were";
    public static string WereTipWord => WereWord;
    public static string CloseLowerTipWord => CloseTipWord;
    public static string YouWereClosePhrase => TitleCaseWord(YouTipWord) + " " + WereTipWord + " " + CloseLowerTipWord;
    /// <summary>Near-miss with no undo/ability: own the almost-clear beat before Fresh Deal.</summary>
    public static string LoseGuidanceNearMissDefault =>
        YouWereClosePhrase + EmDashSeparator + FreshDealTipSentence
        + TipParenOpen + LoseRestartNearMiss + TipParenClose
        + " " + AndTipWord + FinishTheLastCardsPhrase + SentencePeriod;
    /// <summary>Daily near-miss default: close on today's Daily before Fresh Daily (CTA paren).</summary>
    public static string LoseGuidanceNearMissDefaultDaily =>
        YouWereClosePhrase + " " + OnTipWord + TodaysDailyPhrase + EmDashSeparator
        + FreshDailyTipSentence + TipParenOpen + LoseRestartNearMissDaily + TipParenClose
        + " " + AndTipWord + FinishTheLastCardsPhrase + SentencePeriod;

    public static string OnlyWord => "Only";
    public static string OnlyTipWord => OnlyWord;
    public static string AlmostWord => "Almost";
    public static string AlmostTipWord => AlmostWord;
    public static string ThereWord => "there";
    public static string ThereTipWord => ThereWord;
    public static string AlmostThereLead => AlmostTipWord + " " + ThereTipWord + SentencePeriod + " ";
    public static string TodaysWord => TodayWord + "'s";
    public static string TodaysDailyPhrase => TodaysWord + " " + DailyTitle;
    public static string AlmostOnTodaysDailyLead =>
        AlmostTipWord + " " + OnTipWord.TrimEnd() + " " + TodaysDailyPhrase + SentencePeriod + " ";
    public static string FoundationWord => "foundation";
    public static string FoundationTipWord => FoundationWord;
    public static string AwayWord => "away";
    public static string AwayTipWord => AwayWord;
    /// <summary>One-card near-miss lead under ONE CARD LEFT title.</summary>
    public static string LoseOneCardLead =>
        OneTipWord + " " + FoundationTipWord + " " + AwayTipWord + SentencePeriod + " ";
    public static string LoseOneCardDailyLead =>
        OneTipWord + " " + FoundationTipWord + " " + AwayTipWord + " " + OnTipWord + TodaysDailyPhrase + SentencePeriod + " ";
    /// <summary>Multi-card near-miss lead under N CARDS LEFT — title owns the count.</summary>
    public static bool ShowsNearMissCardLead(int remaining) => remaining > 1;
    public static string LoseNearMissLead(int remaining) =>
        !ShowsNearMissCardLead(remaining) ? "" : AlmostThereLead;
    public static string LoseNearMissDailyLead(int remaining) =>
        !ShowsNearMissCardLead(remaining) ? "" : AlmostOnTodaysDailyLead;

    public static string EndedWord => "Ended";
    public static string EndedTipWord => EndedWord;
    public static string AtWord => "at";
    public static string AtTipWord => AtWord;
    public static string EndedAtPhrase => " " + EndedTipWord + " " + AtTipWord + " ";
    public static bool HasMovesTrail(int moveCount) => moveCount > 0;
    public static string LoseMovesTrail(int moveCount) =>
        HasMovesTrail(moveCount) ? EndedAtPhrase + moveCount + " " + MovesTipWord + SentencePeriod : "";

    /// <summary>
    /// Lose guidance priority: undo+near-miss → undo → ability+near-miss → ability → near-miss default → default.
    /// Daily near-miss uses Daily-specific salvage/finish lines.
    /// </summary>
    public static string SelectLoseGuidance(bool canUndo, bool canAbility, bool nearMiss, bool isDaily = false)
    {
        if (canUndo && nearMiss)
            return isDaily ? LoseGuidanceUndoNearMissDaily : LoseGuidanceUndoNearMiss;
        if (canUndo) return LoseGuidanceUndo;
        if (canAbility && nearMiss)
            return isDaily ? LoseGuidanceAbilityNearMissDaily : LoseGuidanceAbilityNearMiss;
        if (canAbility) return LoseGuidanceAbility;
        if (nearMiss)
            return isDaily ? LoseGuidanceNearMissDefaultDaily : LoseGuidanceNearMissDefault;
        return LoseGuidanceDefault;
    }

    /// <summary>
    /// Near-miss lead: Daily title already says DAILY · — multi-card uses Almost there;
    /// one-card Daily keeps "on today's Daily" under ONE CARD LEFT.
    /// </summary>
    public static string ResolveLoseNearLead(bool nearMiss, int remaining, bool isDaily = false) =>
        !nearMiss ? ""
        : IsOneCardNearMiss(nearMiss, remaining)
            ? (isDaily ? LoseOneCardDailyLead : LoseOneCardLead)
            : LoseNearMissLead(remaining);

    /// <summary>
    /// Near-miss: prefer star-band nudge over "Ended at N moves" when both apply —
    /// the nudge already implies the move count sits in a star line.
    /// </summary>
    public static string ResolveLoseMovesTrail(bool nearMiss, int moveCount, string starNudge) =>
        nearMiss && !string.IsNullOrEmpty(starNudge) ? "" : LoseMovesTrail(moveCount);

    public static string LoseSubtext(
        bool canUndo, bool canAbility, int remaining, bool nearMiss, int moveCount, string starNudge, bool isDaily = false)
    {
        // Daily near-miss guidance already names Fresh Daily — no extra CHASE DAILY echo on lose
        return ResolveLoseNearLead(nearMiss, remaining, isDaily)
            + SelectLoseGuidance(canUndo, canAbility, nearMiss, isDaily)
            + ResolveLoseMovesTrail(nearMiss, moveCount, starNudge)
            + (starNudge ?? "");
    }

    /// <summary>Saga map treats every page-end node as boss/apex.</summary>
    public static bool IsBossIndex(int levelIndex) =>
        levelIndex >= 0 && ((levelIndex + 1) % SagaLevelsPerPage) == 0;

    public static string TruncationEllipsis => "…";

    public static string VoyagePrefix => VoyageWord + " ";

    public static string ConstellationApexShort => ConstellationWord + " " + ApexTitle;

    public static string LevelTitleWord => "Level";
    public static string StarTitleWord => "Star";
    public static string LevelNamePrefix => LevelTitleWord + " ";
    public static string StarNamePrefix => StarTitleWord + " ";
    public static string TitleDashGlyph => "-";
    public static string TitleDashSeparator => " " + TitleDashGlyph + " ";
    public static string TitleEnDashSeparator => " – ";
    public static string FinalWord => "Final";
    public static string FinalTipWord => FinalWord;
    public static string FinalStarOfConstellationPrefix =>
        FinalTipWord + " " + StarTitleWord + " " + OfTipWord + " " + ConstellationWord;
    public static string BossName => "Boss";
    public static string ConstellationBossName => ConstellationWord + " " + BossName;

    public static bool HasLevelName(string levelName) => !string.IsNullOrEmpty(levelName);

    /// <summary>Strip colon / dash lead-ins from LevelData.levelName before short-title mapping.</summary>
    public static string StripTitleLead(string levelName)
    {
        if (!HasLevelName(levelName)) return null;
        string name = levelName;
        int colon = name.IndexOf(ReadoutColon.TrimEnd());
        if (colon >= 0 && colon + 1 < name.Length)
            return name.Substring(colon + 1).Trim();

        int dashAscii = name.IndexOf(TitleDashSeparator);
        int dashEn = name.IndexOf(TitleEnDashSeparator);
        int dash = -1;
        string dashSep = TitleDashSeparator;
        if (dashAscii >= 0 && (dashEn < 0 || dashAscii <= dashEn))
        {
            dash = dashAscii;
            dashSep = TitleDashSeparator;
        }
        else if (dashEn >= 0)
        {
            dash = dashEn;
            dashSep = TitleEnDashSeparator;
        }
        if (dash >= 0 && dash + dashSep.Length < name.Length)
            return name.Substring(dash + dashSep.Length).Trim();
        return name.Trim();
    }

    /// <summary>CTA-friendly short title from LevelData.levelName.</summary>
    public static string ShortLevelTitle(string levelName, int maxLen = ShortLevelTitleMaxLen)
    {
        if (!HasLevelName(levelName)) return null;
        maxLen = EnsureTitleMaxLen(maxLen);

        string name = StripTitleLead(levelName);
        if (string.IsNullOrEmpty(name)) return null;

        name = MapShortLevelName(name);
        name = TruncateTitle(name, maxLen);
        return string.IsNullOrEmpty(name) ? null : name;
    }

    public static int EnsureTitleMaxLen(int maxLen) =>
        maxLen < TruncationEllipsis.Length ? TruncationEllipsis.Length : maxLen;

    public static string MapShortLevelName(string name)
    {
        if (IsNumberedPrefix(name, LevelNamePrefix))
            return ApplyNumberedVoyagePrefix(name, LevelNamePrefix);
        if (IsNumberedPrefix(name, StarNamePrefix))
            return ApplyNumberedVoyagePrefix(name, StarNamePrefix);
        if (IsFinalStarTitle(name) || IsBossLevelName(name))
            return ConstellationApexShort;
        return name;
    }

    public static bool NeedsTitleTruncation(string name, int maxLen) =>
        !string.IsNullOrEmpty(name) && name.Length > maxLen;

    public static string TruncateTitle(string name, int maxLen)
    {
        if (!NeedsTitleTruncation(name, maxLen)) return name;
        return name.Substring(0, maxLen - TruncationEllipsis.Length).TrimEnd() + TruncationEllipsis;
    }

    public static bool IsNumberedPrefix(string name, string prefix) =>
        !string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(prefix)
        && name.StartsWith(prefix) && name.Length > prefix.Length && char.IsDigit(name[prefix.Length]);

    public static string ApplyNumberedVoyagePrefix(string name, string prefix) =>
        VoyagePrefix + name.Substring(prefix.Length).Trim();

    public static bool IsBossLevelName(string name) =>
        !string.IsNullOrEmpty(name)
        && (name.Equals(ConstellationBossName, System.StringComparison.OrdinalIgnoreCase)
            || name.Equals(BossName, System.StringComparison.OrdinalIgnoreCase));

    public static bool IsFinalStarTitle(string name) =>
        !string.IsNullOrEmpty(name) && name.StartsWith(FinalStarOfConstellationPrefix);
    #endregion
}
