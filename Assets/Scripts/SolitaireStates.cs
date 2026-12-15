using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class SolitaireStateBase : ISolitaireState
{
    protected SolitaireManager manager;

    public SolitaireStateBase(SolitaireManager manager)
    {
        this.manager = manager;
    }

    public virtual void Enter() { }
    public virtual void Update() { }
    public virtual void Exit() { }
}

public class SolitaireInitState : SolitaireStateBase
{
    private LevelData customLevel;

    public SolitaireInitState(SolitaireManager manager, LevelData customLevel = null) : base(manager)
    {
        this.customLevel = customLevel;
    }

    public override void Enter()
    {
        if (CelestialVFXManager.Instance != null) 
        {
            CelestialVFXManager.Instance.ClearWinConstellation();
            CelestialVFXManager.Instance.FadeHUD(1, 0.2f);
        }

        manager.StopAllCoroutines();
        manager.ClearBoard();
        manager.solitaireHistory.Clear();
        if (manager.victoryPanel != null) manager.victoryPanel.SetActive(false);
        if (manager.gameOverPanel != null) manager.gameOverPanel.SetActive(false);

        int activeSlotLimit = 2;

        if (manager.levelManager == null)
        {
            Debug.LogError("[SolitaireInit] Missing SolitaireLevelManager; cannot deal.");
            return;
        }

        if (customLevel != null)
        {
            manager.activeLevel = customLevel;
            activeSlotLimit = manager.activeLevel.foundationSlots;
            manager.totalCardsInCurrentGame = 0;
            manager.currentDeckPool = new List<CardData>();
            manager.activeCategorySizes = new Dictionary<CardCategory, int>();
            
            manager.levelManager.LoadLevel(-1, out _, out manager.currentDeckPool, out manager.activeCategorySizes, out activeSlotLimit, customLevel);
        }
        else
        {
            manager.levelManager.LoadLevel(manager.levelManager.currentLevelIndex, out manager.activeLevel, out manager.currentDeckPool, out manager.activeCategorySizes, out activeSlotLimit);
        }

        manager.currentLevelTheme = manager.activeLevel != null ? manager.activeLevel.theme : null;
        manager.activeTableauCapacity = manager.activeLevel != null ? manager.activeLevel.tableauCapacity : 0;
        manager.activeUseMysteryCards = manager.activeLevel != null ? manager.activeLevel.useMysteryCards : false;
        manager.activeMysteryChance = manager.activeLevel != null ? manager.activeLevel.mysteryChance : 0f;
        manager.activeLockedSlots = manager.activeLevel != null ? manager.activeLevel.lockedFoundationSlots : 0;
        // Void / zero-foundation boards cannot lock slots they don't have.
        if (activeSlotLimit <= 0)
            manager.activeLockedSlots = 0;
        else
            manager.activeLockedSlots = Mathf.Clamp(manager.activeLockedSlots, 0, Mathf.Max(0, activeSlotLimit - 1));

        manager.ApplyGlobalTheme(manager.currentLevelTheme);

        if (manager.moveCountText != null) manager.moveCountText.text = "Moves: 0";

        if (manager.currentDeckPool == null) manager.currentDeckPool = new List<CardData>();
        if (manager.stock == null) manager.stock = new List<CardData>();

        int foundationSlotCount = manager.foundationPiles != null ? manager.foundationPiles.Length : 4;

        List<CardData> solveDeck = new List<CardData>(manager.currentDeckPool);
        int attempts = 0;
        bool solvable = false;
        System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();

        while (!solvable && attempts < 5000)
        {
            attempts++;
            manager.ShuffleList(solveDeck);
            solvable = SolitaireSolver.FastSimulation(
                solveDeck,
                activeSlotLimit,
                foundationSlotCount,
                manager.currentDeckPool.Count,
                manager.activeCategorySizes,
                manager.currentDeckPool,
                manager.activeTableauCapacity,
                manager.activeLockedSlots);
        }
        sw.Stop();
        ShipLog.Info($"Level initialization: Solvable={solvable} in {attempts} attempts ({sw.ElapsedMilliseconds}ms).");

        manager.completedCardsCount = 0;
        manager.moveCount = 0;
        manager.lastStarCount = 3;
        manager.totalCardsInCurrentGame = manager.currentDeckPool.Count;
        manager.foundationCategories = new CardCategory?[foundationSlotCount];
        manager.stock.Clear();
        manager.stock.AddRange(solveDeck);

        manager.foundations = new List<CardData>[foundationSlotCount];
        for (int i = 0; i < manager.foundations.Length; i++) manager.foundations[i] = new List<CardData>();
        manager.tableaus = new List<CardData>[7];
        for (int i = 0; i < 7; i++) manager.tableaus[i] = new List<CardData>();

        List<CardData> tempStock = new List<CardData>(manager.stock);
        for (int i = 0; i < 7; i++)
        {
            for (int j = 0; j <= i; j++)
            {
                if (tempStock.Count > 0)
                {
                    manager.tableaus[i].Add(tempStock[0]);
                    tempStock.RemoveAt(0);
                }
            }
        }
        manager.stock = tempStock;

        manager.SetupPileComponents(activeSlotLimit);
        if (manager.GetComponent<AbilitySystem>() != null) manager.GetComponent<AbilitySystem>().Initialize(manager.activeLevel);
        manager.UpdateMoveCountText();

        ModifierHud.Ensure()?.ShowForLevel(manager.activeLevel, manager);
        OnboardingTipSystem.Ensure()?.NotifyLevelStarted(manager.activeLevel);

        manager.ChangeState(new SolitaireDealingState(manager));
    }
}

public class SolitaireDealingState : SolitaireStateBase
{
    public SolitaireDealingState(SolitaireManager manager) : base(manager) { }

    public override void Enter()
    {
        manager.StartCoroutine(manager.InternalDealRoutine());
    }
}

public class SolitairePlayState : SolitaireStateBase
{
    private float idleTimer;
    private int lastMoveCount;
    private bool hintedThisIdle;
    private float idleHintSeconds = 9f;

    public SolitairePlayState(SolitaireManager manager) : base(manager) { }

    public override void Enter()
    {
        // Daily deal consumes the date-seeded stream through shuffle + mystery rolls; restore now
        manager.ApplyPendingRngRestore();
        // Tiny/Void deals can be stuck immediately after the deal animation
        manager.CheckGameOver();

        idleTimer = 0f;
        hintedThisIdle = false;
        lastMoveCount = manager.moveCount;
        // L1 breathes; late campaign nudges sooner; Daily/Void get more think-time
        int idx = manager.levelManager != null ? manager.levelManager.currentLevelIndex : 0;
        bool daily = manager.activeLevel != null && manager.activeLevel.isDailyChallenge;
        bool voidBoard = daily && (manager.activeLevel.isTheVoid || manager.activeLevel.foundationSlots == 0);
        // Deep Void gets the longest think window; Tight stays slightly snappier.
        if (voidBoard)
        {
            string aid = manager.activeLevel.dailyArchetypeId ?? "";
            idleHintSeconds = aid.EndsWith(".Deep") ? 13.5f : (aid.EndsWith(".Tight") ? 11f : 12f);
            // Final hours — nudge a bit sooner so streak clock can surface.
            if (DailyChallengeManager.HoursUntilLocalMidnight() <= 3)
                idleHintSeconds = Mathf.Max(8.5f, idleHintSeconds - 1.5f);
        }
        else if (daily)
        {
            idleHintSeconds = 10.5f;
            string aid = manager.activeLevel.dailyArchetypeId ?? "";
            if (aid == "CapSqueeze") idleHintSeconds = 9.5f; // column pressure wants a quicker whisper
            if (DailyChallengeManager.HoursUntilLocalMidnight() <= 3)
                idleHintSeconds = Mathf.Max(8f, idleHintSeconds - 1.5f);
        }
        else idleHintSeconds = idx == 0 ? 5.0f : (idx >= 10 ? 2.4f : (idx >= 5 ? 3.0f : 3.6f));
        manager.StartCoroutine(LevelKickoffToast());
    }

    private IEnumerator LevelKickoffToast()
    {
        // Delay past onboarding tips; spotlight bosses, page starts, and first-of-kind lessons
        yield return new WaitForSeconds(1.35f);
        if (manager == null || manager.activeLevel == null || manager.levelManager == null) yield break;
        // Daily start toast already fired from MainMenuManager — don't double-speak.
        if (manager.activeLevel.isDailyChallenge) yield break;
        int idx = manager.levelManager.currentLevelIndex;
        LevelData level = manager.activeLevel;
        string name = level.levelName ?? "";
        bool boss = idx >= 0 && ((idx % 10) == 9
            || name.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0);
        bool apex = idx == 14
            || name.IndexOf("Apex", System.StringComparison.OrdinalIgnoreCase) >= 0;
        bool pageStart = idx == 0 || idx == 10;
        bool firstMystery = idx == 1 && level.useMysteryCards;
        bool firstLock = level.lockedFoundationSlots > 0 && idx == 3;
        bool vaultLesson = idx == 6 && level.lockedFoundationSlots >= 2;
        bool firstCap = idx == 2 && level.tableauCapacity > 0;
        bool nebula = level.isNebulaNode;
        if (!boss && !apex && !pageStart && !firstMystery && !firstLock && !vaultLesson && !firstCap && !nebula) yield break;
        int colon = name.IndexOf(':');
        if (colon > 0 && colon < name.Length - 1)
            name = name.Substring(colon + 1).Trim();
        if (string.IsNullOrEmpty(name)) yield break;

        string msg;
        if (boss) msg = $"Boss — {name}";
        else if (apex) msg = $"Apex — {name}";
        else if (firstMystery) msg = "Mystery cards — peek with a flip";
        else if (firstCap) msg = $"Column cap {level.tableauCapacity} — plan ahead";
        else if (firstLock) msg = "Locked foundations — clear to unlock";
        else if (vaultLesson) msg = "Two locks — clear categories to open them";
        else if (nebula) msg = $"Nebula — {name}";
        else msg = name;
        PlayFeedbackToast.Ensure()?.Show(msg, 2.15f);
    }

    public override void Update()
    {
        manager.CheckWinCondition();

        if (manager.moveCount != lastMoveCount)
        {
            lastMoveCount = manager.moveCount;
            idleTimer = 0f;
            hintedThisIdle = false;
            GameObject hintBtn = GameObject.Find("HintButton");
            if (hintBtn != null)
            {
                var juice = hintBtn.GetComponent<UIButtonJuice>();
                if (juice != null) juice.SetPulse(false);
            }
            return;
        }

        idleTimer += Time.deltaTime;
        if (!hintedThisIdle && idleTimer >= idleHintSeconds)
        {
            hintedThisIdle = true;
            manager.SoftIdleHint();
        }
    }
}

public class SolitaireWinState : SolitaireStateBase
{
    private bool rewardsGranted;

    public SolitaireWinState(SolitaireManager manager) : base(manager) { }

    public override void Enter()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelWin();
        MobileHaptics.WinCelebration();

        // Gather all cards and play the celestial sequence
        if (CelestialVFXManager.Instance != null && manager.activeLevel != null)
        {
            List<Transform> cards = manager.GetAllCardTransforms();
            var shape = manager.activeLevel.constellationShape;
            if (cards != null && cards.Count > 0 && shape != null && shape.Count > 0)
                CelestialVFXManager.Instance.PlayWinConstellation(cards, shape);
        }

        if (manager.victoryPanel != null && !manager.victoryPanel.activeSelf)
        {
            // Delay the victory panel slightly to allow the sequence to be seen
            manager.StartCoroutine(DelayedVictoryPanel());
        }
    }

    private IEnumerator DelayedVictoryPanel()
    {
        float delay = 0.06f;
        if (CelestialVFXManager.Instance != null) delay = CelestialVFXManager.Instance.winSequenceDelay;
        yield return new WaitForSeconds(delay);

        // Restart/menu StopAllCoroutines usually cancels this; still guard leave-to-menu / new deal
        if (manager == null || manager.victoryPanel == null) yield break;
        if (!manager.IsInWinState) yield break;

        // Win sequence fades the HUD; restore so victory CTAs / later menus stay usable
        if (CelestialVFXManager.Instance != null)
            CelestialVFXManager.Instance.FadeHUD(1f, 0.25f);

        manager.victoryPanel.SetActive(true);
        if (manager.winParticles != null) manager.winParticles.Play();

        int stars = 0;
        if (manager.activeLevel != null)
        {
            if (manager.moveCount <= manager.activeLevel.threeStarMoves) stars = 3;
            else if (manager.moveCount <= manager.activeLevel.twoStarMoves) stars = 2;
            else stars = 1;
        }

        int coinsEarned = stars * 5;
        // Boss / page-climax nodes pay a flat bonus so abilities stay funded for harder maps.
        bool bossNode = manager.activeLevel != null && manager.activeLevel.levelName != null &&
            (manager.activeLevel.levelName.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0
             || manager.activeLevel.levelName.IndexOf("Final Star", System.StringComparison.OrdinalIgnoreCase) >= 0
             || manager.activeLevel.levelName.IndexOf("Apex", System.StringComparison.OrdinalIgnoreCase) >= 0);
        if (bossNode) coinsEarned += 10;

        string dailySummary = null;
        DailyClearResult dailyResult = default;

        if (!rewardsGranted && ProgressionManager.Instance != null)
        {
            rewardsGranted = true;

            if (manager.levelManager != null && manager.levelManager.currentLevelIndex >= 0)
            {
                ProgressionManager.Instance.UnlockNextLevel(manager.levelManager.currentLevelIndex);
                ProgressionManager.Instance.SaveStars(manager.levelManager.currentLevelIndex, stars);
            }

            // Grant coins for campaign and daily wins (daily previously showed coins without awarding them)
            ProgressionManager.Instance.AddCoins(coinsEarned);

            bool isDaily = manager.levelManager != null && (manager.levelManager.currentLevelIndex == -1
                || (manager.activeLevel != null && manager.activeLevel.isDailyChallenge));
            if (isDaily)
            {
                bool isVoid = manager.activeLevel != null &&
                    (manager.activeLevel.isTheVoid || manager.activeLevel.foundationSlots == 0);
                int clearYmd = manager.activeLevel != null && manager.activeLevel.dailyDateYmd > 0
                    ? manager.activeLevel.dailyDateYmd
                    : 0;
                dailyResult = ProgressionManager.Instance.RecordDailyClear(isVoid, clearYmd);
                dailySummary = dailyResult.summaryLine;
                if (dailyResult.firstClearToday && manager.activeLevel != null)
                {
                    string label = DailyChallengeManager.DisplayNameForArchetypeId(manager.activeLevel.dailyArchetypeId);
                    string aid = manager.activeLevel.dailyArchetypeId ?? "";
                    if (isVoid && !string.IsNullOrEmpty(label))
                        dailySummary = $"{label} cleared · {dailySummary}";
                    else if (aid == "CapSqueeze")
                        dailySummary = $"Cap Squeeze cleared · {dailySummary}";
                    else if (aid == "LockArchive")
                        dailySummary = $"Lock Archive cracked · {dailySummary}";
                    else if (aid == "MysteryForge")
                        dailySummary = $"Forge cleared · {dailySummary}";
                    else if (aid == "TwinBeams")
                        dailySummary = $"Twin Beams cleared · {dailySummary}";
                    else if (aid == "TripleVeil")
                        dailySummary = $"Veil lifted · {dailySummary}";
                    else if (aid == "WideSky")
                        dailySummary = $"Wide Sky cleared · {dailySummary}";
                    else if (!string.IsNullOrEmpty(label))
                        dailySummary = $"{label} cleared · {dailySummary}";
                }
                int bonus = dailyResult.streakBonusCoins + dailyResult.milestoneBonusCoins
                    + dailyResult.voidBonusCoins + dailyResult.comebackBonusCoins;
                if (dailyResult.firstClearToday && bonus > 0)
                    coinsEarned += bonus;
                if (dailyResult.firstClearToday &&
                    (dailyResult.newBestStreak || dailyResult.milestoneBonusCoins > 0 || dailyResult.wasComeback))
                    MobileHaptics.Light();

                // Toast-only calendar tease after a real clear (celebration panel owned elsewhere).
                if (dailyResult.firstClearToday && !string.IsNullOrEmpty(dailySummary))
                {
                    if (isVoid && ProgressionManager.Instance != null)
                    {
                        int voids = ProgressionManager.Instance.GetVoidClears();
                        if (voids == 3 || voids == 7 || (voids > 0 && voids % 7 == 0))
                        {
                            if (voids == 3) dailySummary += " · Void Triad!";
                            else if (voids == 7) dailySummary += " · Void Week!";
                            else dailySummary += $" · Void×{voids / 7}!";
                            MobileHaptics.Light();
                        }
                    }
                    string voidTease = isVoid
                        ? DailyRetentionCopy.NextVoidAfterTodayOrNull()
                        : DailyRetentionCopy.UpcomingVoidTease();
                    if (!string.IsNullOrEmpty(voidTease))
                        dailySummary += $" · {voidTease}";
                    else if (dailyResult.streak == 2)
                        dailySummary += " · Triad tomorrow if you clear";
                    else if (dailyResult.streak == 6)
                        dailySummary += " · Week streak tomorrow if you clear";
                }
            }

            if (AbilitySystem.Instance != null)
                AbilitySystem.Instance.UpdateHUDCoins();
        }

        if (CelestialVFXManager.Instance != null)
        {
            CelestialVFXManager.Instance.RefreshBackgroundStars();
        }

        manager.ShowVictoryUI(stars, coinsEarned, dailySummary);

        // Campaign hook after the star/coins toast — skip on daily (streak toast owns that beat).
        if (string.IsNullOrEmpty(dailySummary))
            manager.StartCoroutine(DeferredContinueNudge());
    }

    private IEnumerator DeferredContinueNudge()
    {
        yield return new WaitForSecondsRealtime(0.08f);
        int idx = manager.levelManager != null ? manager.levelManager.currentLevelIndex : -1;
        if (idx == 0)
            PlayFeedbackToast.Ensure()?.Show("Nice clear — Play continues into Level 2!", 2.8f);
        else if (idx > 0 && idx < 9)
            PlayFeedbackToast.Ensure()?.Show("Constellation grows. One more level?", 2.45f);
        else if (idx == 9)
            PlayFeedbackToast.Ensure()?.Show("Boss down — the next map page awaits!", 2.9f);
        else if (idx == 10)
            PlayFeedbackToast.Ensure()?.Show("New constellation — keep going!", 2.45f);
        else if (idx > 10 && idx < 14)
            PlayFeedbackToast.Ensure()?.Show("Keep climbing — Apex awaits!", 2.45f);
        else if (idx == 14)
            PlayFeedbackToast.Ensure()?.Show("Apex cleared — hunt leftover stars on the map!", 2.9f);
    }
}

public class SolitaireGameOverState : SolitaireStateBase
{
    public SolitaireGameOverState(SolitaireManager manager) : base(manager) { }

    public override void Enter()
    {
        if (ScreenShake.Instance != null) ScreenShake.Instance.Shake(0.16f, 0.12f);
        PlayFeedbackToast.Ensure()?.Show(BuildDailyAwareGameOverToast(manager), 2.2f);
        if (CelestialVFXManager.Instance != null)
            CelestialVFXManager.Instance.FadeHUD(1f, 0.2f);
        // Streak-at-risk Daily/Void loses get a light haptic so the anxiety lands.
        if (manager != null && manager.activeLevel != null && manager.activeLevel.isDailyChallenge
            && ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasClearedDailyToday()
            && ProgressionManager.Instance.GetDailyStreak() > 0)
            MobileHaptics.Light();
        if (manager.gameOverPanel != null && !manager.gameOverPanel.activeSelf)
        {
            manager.gameOverPanel.SetActive(true);
            GameOverPanelController.AttachAndShow(manager.gameOverPanel, manager);
        }
    }

    private static string BuildDailyAwareGameOverToast(SolitaireManager manager)
    {
        bool daily = manager != null && manager.activeLevel != null && manager.activeLevel.isDailyChallenge;
        if (!daily) return "No legal moves — recover or restart";

        bool isVoid = manager.activeLevel.isTheVoid || manager.activeLevel.foundationSlots == 0;
        string mode = DailyChallengeManager.DisplayNameForArchetypeId(manager.activeLevel.dailyArchetypeId);
        if (string.IsNullOrEmpty(mode)) mode = isVoid ? "Void" : "Archive";
        string jammed = isVoid ? $"{mode} jammed" : $"{mode} stalled";

        int streak = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetDailyStreak() : 0;
        bool cleared = ProgressionManager.Instance != null && ProgressionManager.Instance.HasClearedDailyToday();
        if (cleared)
            return $"{jammed} — practice deal, streak already safe";
        if (streak > 0)
        {
            int hours = DailyChallengeManager.HoursUntilLocalMidnight();
            string voidTease = DailyRetentionCopy.UpcomingVoidTease();
            if (hours <= 3)
                return $"{jammed} — {DailyRetentionCopy.DiesInClock(streak)}";
            if (!string.IsNullOrEmpty(voidTease) && !isVoid)
                return $"{jammed} — streak {streak} · {voidTease}";
            return $"{jammed} — streak {streak} still needs a clear";
        }
        return $"{jammed} — recover or fresh deal";
    }
}
