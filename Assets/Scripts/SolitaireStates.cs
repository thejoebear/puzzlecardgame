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

        int activeSlotLimit;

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

        manager.ApplyGlobalTheme(manager.currentLevelTheme);

        if (manager.moveCountText != null) manager.moveCountText.text = "Moves: 0";

        List<CardData> solveDeck = new List<CardData>(manager.currentDeckPool);
        int attempts = 0;
        bool solvable = false;
        System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();

        while (!solvable && attempts < 5000)
        {
            attempts++;
            manager.ShuffleList(solveDeck);
            solvable = SolitaireSolver.FastSimulation(solveDeck, activeSlotLimit, manager.foundationPiles.Length, manager.currentDeckPool.Count, manager.activeCategorySizes, manager.currentDeckPool, manager.activeTableauCapacity, manager.activeLockedSlots);
        }
        sw.Stop();
        ShipLog.Info($"Level initialization: Solvable={solvable} in {attempts} attempts ({sw.ElapsedMilliseconds}ms).");

        manager.completedCardsCount = 0;
        manager.moveCount = 0;
        manager.lastStarCount = 3;
        manager.stakeWarnedForStars = 0;
        manager.stakeFinalWarnedForStars = 0;
        manager.rewardedCategoryClears.Clear();
        manager.totalCardsInCurrentGame = manager.currentDeckPool.Count;
        manager.foundationCategories = new CardCategory?[manager.foundationPiles.Length];
        manager.stock.Clear();
        manager.stock.AddRange(solveDeck);

        manager.foundations = new List<CardData>[manager.foundationPiles.Length];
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
        int startIndex = manager.levelManager != null ? manager.levelManager.currentLevelIndex : -1;
        OnboardingTipSystem.Ensure()?.NotifyLevelStarted(manager.activeLevel, startIndex);
        FirstSessionHook.Instance?.NotifyLevelStarted(manager.activeLevel, startIndex);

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
        if (voidBoard)
        {
            string aid = manager.activeLevel.dailyArchetypeId ?? "";
            idleHintSeconds = aid.EndsWith(".Deep") ? 13.5f : (aid.EndsWith(".Tight") ? 11f : 12f);
            if (DailyChallengeManager.HoursUntilLocalMidnight() <= 3)
                idleHintSeconds = Mathf.Max(8.5f, idleHintSeconds - 1.5f);
        }
        else if (daily)
        {
            idleHintSeconds = 10.5f;
            string aid = manager.activeLevel.dailyArchetypeId ?? "";
            if (aid == "CapSqueeze") idleHintSeconds = 9.5f;
            if (DailyChallengeManager.HoursUntilLocalMidnight() <= 3)
                idleHintSeconds = Mathf.Max(8f, idleHintSeconds - 1.5f);
        }
        else
            // Keep PR #3 soft-idle timings; first-session stock tip fires earlier (~3.25s) and ends before this.
            idleHintSeconds = idx == 0 ? 5.0f : (idx >= 10 ? 2.4f : (idx >= 5 ? 3.0f : 3.6f));
        manager.MarkPlayerInteraction();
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
        // L2 ships without mystery (first-session teach pace); first mystery lesson is L3.
        bool firstMystery = idx == 2 && level.useMysteryCards;
        bool firstLock = level.lockedFoundationSlots > 0 && idx == 3;
        bool vaultLesson = idx == 6 && level.lockedFoundationSlots >= 2;
        bool firstCap = idx == 2 && level.tableauCapacity > 0;
        bool nebula = level.isNebulaNode;
        if (!boss && !apex && !pageStart && !firstMystery && !firstLock && !vaultLesson && !firstCap && !nebula) yield break;
        bool early = FirstSessionHook.Instance != null && FirstSessionHook.Instance.IsEarlySession();
        // First-session L1 already has stack coaching — skip the duplicate name toast.
        if (pageStart && idx == 0 && early)
            yield break;
        // Early session: OnboardingTipSystem already queues tip_mystery / tip_capacity / tip_locks.
        if (early && (firstMystery || firstCap || firstLock))
            yield break;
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
            manager.MarkPlayerInteraction();
            return;
        }

        idleTimer += Time.deltaTime;
        if (!hintedThisIdle && idleTimer >= idleHintSeconds)
        {
            hintedThisIdle = true;
            manager.SoftIdleHint();
            // Layer first-session copy on PR #3's visual idle hint (once).
            FirstSessionHook.Instance?.NotifySoftIdleHint();
        }
    }
}

/// <summary>
/// Win flow: clear lose overlay → constellation sequence → delayed Present (copy/CTAs) → winParticles.
/// Celebration UX owns Present/copy; juice owns sequence SFX/VFX.
/// </summary>
public class SolitaireWinState : SolitaireStateBase
{
    private bool rewardsGranted;

    public SolitaireWinState(SolitaireManager manager) : base(manager) { }

    public override void Enter()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelWin();
        MobileHaptics.WinCelebration();

        // Never leave a lose panel up under a win sequence
        if (manager.gameOverPanel != null) manager.gameOverPanel.SetActive(false);
        // Clear any leftover win particles before constellation → Present → Play
        VictoryPanelController.StopWinParticles(manager);

        // Gather all cards and play the celestial sequence
        if (CelestialVFXManager.Instance != null && manager.activeLevel != null)
        {
            List<Transform> cards = manager.GetAllCardTransforms();
            CelestialVFXManager.Instance.PlayWinConstellation(cards, manager.activeLevel.constellationShape);
        }

        if (manager.victoryPanel != null)
        {
            // Always schedule Present — even if the panel was left active, DelayedVictoryPanel
            // re-runs copy/CTAs after the constellation beat (celebration owns Present timing).
            manager.StartCoroutine(DelayedVictoryPanel());
        }
    }

    private IEnumerator DelayedVictoryPanel()
    {
        // Snappy fallback from playability #3; VFX manager still owns constellation beat when present
        float delay = 0.06f;
        if (CelestialVFXManager.Instance != null) delay = CelestialVFXManager.Instance.winSequenceDelay;
        // High-impact a11y: skip long win wait under Reduced Motion (prefs-compatible with juice).
        delay = AccessibilitySettings.MotionDuration(delay);
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        // Restart/menu StopAllCoroutines usually cancels this; still guard leave-to-menu / new deal
        if (manager == null || manager.victoryPanel == null) yield break;
        if (!manager.IsInWinState) yield break;

        // Win sequence fades the HUD; restore so victory CTAs / later menus stay usable
        if (CelestialVFXManager.Instance != null)
            CelestialVFXManager.Instance.FadeHUD(1f, 0.25f);

        int stars = 0;
        if (manager.activeLevel != null)
            stars = CelebrationCopy.StarsFromMoves(
                manager.moveCount,
                manager.activeLevel.threeStarMoves,
                manager.activeLevel.twoStarMoves);

        int levelIndex = manager.levelManager != null ? manager.levelManager.currentLevelIndex : -2;
        bool firstClear = false;
        bool bossNode = false;
        int prevStars = 0;
        int starImprove = 0;
        int previousBestStars = 0;

        string levelName = manager.activeLevel != null ? manager.activeLevel.levelName : null;
        bossNode = AbilityEconomy.IsBossLevel(levelName, levelIndex);

        if (levelIndex >= 0 && ProgressionManager.Instance != null)
        {
            prevStars = ProgressionManager.Instance.GetStars(levelIndex);
            previousBestStars = prevStars;
            firstClear = prevStars <= 0;
        }

        bool isCampaign = levelIndex >= 0;
        int coinsEarned = AbilityEconomy.WinPayout(stars, prevStars, isCampaign, bossNode, out starImprove);

        int earlyBonus = 0;
        string dailySummary = null;
        if (!rewardsGranted && ProgressionManager.Instance != null)
        {
            rewardsGranted = true;

            if (levelIndex >= 0)
            {
                ProgressionManager.Instance.UnlockNextLevel(levelIndex);
                ProgressionManager.Instance.SaveStars(levelIndex, stars);
            }

            // Grant coins for campaign and daily wins (daily previously showed coins without awarding them)
            ProgressionManager.Instance.AddCoins(coinsEarned);

            bool isDaily = levelIndex == -1
                || (manager.activeLevel != null && manager.activeLevel.isDailyChallenge);
            if (isDaily)
            {
                bool isVoid = manager.activeLevel != null &&
                    (manager.activeLevel.isTheVoid || manager.activeLevel.foundationSlots == 0);
                int clearYmd = manager.activeLevel != null && manager.activeLevel.dailyDateYmd > 0
                    ? manager.activeLevel.dailyDateYmd
                    : 0;
                DailyClearResult dailyResult = ProgressionManager.Instance.RecordDailyClear(isVoid, clearYmd);
                dailySummary = dailyResult.summaryLine;
                if (dailyResult.firstClearToday && manager.activeLevel != null)
                {
                    string label = DailyChallengeManager.DisplayNameForArchetypeId(manager.activeLevel.dailyArchetypeId);
                    if (!string.IsNullOrEmpty(label))
                        dailySummary = $"{label} cleared · {dailySummary}";
                }
                int bonus = dailyResult.streakBonusCoins + dailyResult.milestoneBonusCoins
                    + dailyResult.voidBonusCoins + dailyResult.comebackBonusCoins;
                if (dailyResult.firstClearToday && bonus > 0)
                {
                    coinsEarned += bonus;
                    ProgressionManager.Instance.AddCoins(bonus);
                }
                if (dailyResult.firstClearToday && !string.IsNullOrEmpty(dailySummary))
                {
                    string voidTease = isVoid
                        ? DailyRetentionCopy.NextVoidAfterTodayOrNull()
                        : DailyRetentionCopy.UpcomingVoidTease();
                    if (!string.IsNullOrEmpty(voidTease))
                        dailySummary += $" · {voidTease}";
                }
            }

            if (AbilitySystem.Instance != null)
                AbilitySystem.Instance.UpdateHUDCoins();

            // First-session sugar — campaign only; Daily/Void untouched.
            if (manager.levelManager != null && !isDaily)
            {
                MainMenuManager menu = Object.FindAnyObjectByType<MainMenuManager>();
                FirstSessionHook hook = FirstSessionHook.Ensure(menu);
                if (hook != null)
                    earlyBonus = hook.GrantEarlyWinBonus(manager.levelManager.currentLevelIndex, stars);
            }
        }

        if (CelestialVFXManager.Instance != null)
        {
            CelestialVFXManager.Instance.RefreshBackgroundStars();
        }

        // Present copy/CTAs first (activates panel) so prefab defaults never flash; then juice particles.
        // StopWinParticles already ran on Enter — only Play after Present.
        if (manager.gameOverPanel != null) manager.gameOverPanel.SetActive(false);
        manager.ShowVictoryUI(stars, coinsEarned + earlyBonus, dailySummary, prevStars);
        if (manager.winParticles != null) manager.winParticles.Play();

        // Readable payout breakdown so reward pacing feels intentional.
        string payout = stars == 3 ? "3★" : (stars == 2 ? "2★" : "1★");
        string extras = "";
        if (bossNode) extras += $" · boss +{AbilityEconomy.BossBonus}";
        if (firstClear && levelIndex >= 0) extras += $" · first clear +{AbilityEconomy.FirstClearBonus}";
        else if (starImprove > 0) extras += $" · star improve +{starImprove * AbilityEconomy.CoinsPerStar}";
        else if (!firstClear && levelIndex >= 0) extras += $" · revisit +{AbilityEconomy.RevisitConsolation}";
        int dripPaid = manager.rewardedCategoryClears.Count * AbilityEconomy.CategoryClearDrip;
        if (dripPaid > 0) extras += $" · mid-hand clears +{dripPaid}";
        int spent = AbilitySystem.Instance != null ? AbilitySystem.Instance.CoinsSpentThisDeal : 0;
        if (spent > 0) extras += $" · spent {spent}";
        string winLine = $"{payout} · +{coinsEarned} {AbilityEconomy.CoinWord(coinsEarned)}{extras}";
        if (ProgressionManager.Instance != null)
            winLine += $" · {AbilityEconomy.WalletCue(ProgressionManager.Instance.GetCoins())}";
        PlayFeedbackToast.Ensure()?.Show(winLine, 2.8f);

        // Quiet banked / net payoff beat after the breakdown toast (wallet already on the payout line).
        if (AbilitySystem.Instance != null
            && AbilitySystem.Instance.isNebulaActive
            && ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.NebulaWin))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.NebulaWin);
            PlayFeedbackToast.Ensure()?.Show("Nebula still running at the win — free stacks paid off", 2.2f);
        }

        if (spent <= 0 && coinsEarned > 0)
        {
            PlayFeedbackToast.Ensure()?.Show("Coins banked — abilities ready next deal", 2.0f);
        }
        else if (spent > 0 && coinsEarned > spent)
        {
            PlayFeedbackToast.Ensure()?.Show(
                $"Abilities paid off — net +{coinsEarned - spent} this deal", 2.2f);
        }
        else if (spent > 0 && coinsEarned == spent)
        {
            PlayFeedbackToast.Ensure()?.Show("Abilities broke even — wallet held this deal", 2.0f);
        }
        else if (spent > coinsEarned)
        {
            PlayFeedbackToast.Ensure()?.Show(
                "Abilities carried the dig — next clear restocks", 2.2f);
        }

        if (!string.IsNullOrEmpty(dailySummary))
        {
            // Daily/Void streak toast owns this beat — skip campaign continue nudge.
        }
        else if (earlyBonus > 0 || (FirstSessionHook.Instance != null && FirstSessionHook.Instance.IsEarlySession()))
        {
            // First-session owns the post-victory toast lane (bonus copy).
            FirstSessionHook.Instance?.DecorateVictory(stars, coinsEarned, earlyBonus);
        }
        else
        {
            // Campaign hook after the star/coins toast so both read
            manager.StartCoroutine(DeferredContinueNudge());
        }
    }

    private IEnumerator DeferredContinueNudge()
    {
        yield return new WaitForSecondsRealtime(0.08f);

        int sessionNew = CollectionManager.Instance != null ? CollectionManager.Instance.GetSessionNewCount() : 0;
        // First-ever atlas restores: point players at the journal once (in-level toasts already fire per clear).
        if (sessionNew > 0 && PlayerPrefs.GetInt("AtlasMenuHintShown", 0) == 0)
        {
            PlayerPrefs.SetInt("AtlasMenuHintShown", 1);
            PlayerPrefs.Save();
            PlayFeedbackToast.Ensure()?.Show("Eternal Atlas unlocked leaves — open it from the main menu.", 2.8f);
            yield break;
        }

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

/// <summary>
/// Lose flow: AttachAndShow activates then refreshes guidance every enter (gate needs active GO).
/// Undo/ability call ResumeFromLoseIfNeeded. Celebration UX owns copy/CTAs; juice owns panel settle-in.
/// </summary>
public class SolitaireGameOverState : SolitaireStateBase
{
    public SolitaireGameOverState(SolitaireManager manager) : base(manager) { }

    public override void Enter()
    {
        if (ScreenShake.Instance != null) ScreenShake.Instance.Shake(0.16f, 0.12f);
        // First jam / early session: panel + TipFirstLoss own the recovery copy — skip the generic toast.
        bool firstLoss = FirstSessionHook.Instance != null && FirstSessionHook.Instance.IsFirstLossPending();
        bool early = FirstSessionHook.Instance != null && FirstSessionHook.Instance.IsEarlySession();
        bool daily = manager != null && manager.activeLevel != null && manager.activeLevel.isDailyChallenge;
        if (!firstLoss && !early)
            PlayFeedbackToast.Ensure()?.Show(BuildDailyAwareGameOverToast(manager), 2.2f);
        else if (daily && !firstLoss)
            PlayFeedbackToast.Ensure()?.Show(BuildDailyAwareGameOverToast(manager), 2.2f);
        if (CelestialVFXManager.Instance != null)
            CelestialVFXManager.Instance.FadeHUD(1f, 0.2f);
        if (daily && ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasClearedDailyToday()
            && ProgressionManager.Instance.GetDailyStreak() > 0)
            MobileHaptics.Light();

        if (manager.gameOverPanel != null)
        {
            // Always refresh guidance (near-miss / undo / ability) — juice settle-in is separate.
            GameOverPanelController.AttachAndShow(manager.gameOverPanel, manager);
        }

        // Soft economy nudge: if they can still afford a cast, abilities are the recovery lever.
        manager.StartCoroutine(DeferredAbilityRecoveryTip());
    }

    private IEnumerator DeferredAbilityRecoveryTip()
    {
        yield return new WaitForSecondsRealtime(0.8f);
        if (AbilitySystem.Instance == null || ProgressionManager.Instance == null) yield break;

        int coins = ProgressionManager.Instance.GetCoins();

        // Broke after spending this deal: top up to Sight so the retry can still cast.
        // (No free coins if they never spent — avoids game-over farming.)
        if (coins < AbilityEconomy.SightCostDefault && AbilitySystem.Instance.SpentCoinsThisDeal)
        {
            int grant = AbilityEconomy.SightCostDefault - coins;
            ProgressionManager.Instance.AddCoins(grant);
            // Own the Sight-ready beat so the affordable-cross tip doesn't double.
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.SightAffordable);
            AbilitySystem.Instance.UpdateHUDCoins();
            int wallet = ProgressionManager.Instance.GetCoins();
            PlayFeedbackToast.Ensure()?.Show(
                $"+{grant} {AbilityEconomy.CoinWord(grant)} — Sight ready · {AbilityEconomy.WalletCue(wallet)}", 2.8f);
            yield break;
        }

        string tip = null;
        bool hasMystery = AbilitySystem.Instance.HasMysteriesOnBoard();
        bool hasPull = AbilitySystem.Instance.HasLegalPullTargets();

        // Prefer a spend that can still help this board before the premium dig.
        if (hasMystery && coins >= AbilityEconomy.SightCostDefault)
            tip = $"Stuck? Sight ({AbilityEconomy.SightCostDefault}) can reveal mysteries";
        else if (hasPull && coins >= AbilityEconomy.PullCostDefault)
            tip = $"Stuck? Pull ({AbilityEconomy.PullCostDefault}) may clear a path";
        else if (coins >= AbilityEconomy.NebulaCostDefault)
            tip = $"Stuck? Nebula ({AbilityEconomy.NebulaCostDefault}) buys free stacks to dig out";
        else if (coins >= AbilityEconomy.PullCostDefault)
            tip = $"Stuck? Pull ({AbilityEconomy.PullCostDefault}) may clear a path";
        else if (coins >= AbilityEconomy.SightCostDefault)
            tip = $"Stuck? Sight ({AbilityEconomy.SightCostDefault}) can reveal mysteries";
        else if (hasMystery && AbilityEconomy.IsNearMiss(coins, AbilityEconomy.SightCostDefault))
            tip = $"Stuck? {AbilityEconomy.Shortfall(coins, AbilityEconomy.SightCostDefault)} more for Sight — clear a category next deal";
        else if (hasPull && AbilityEconomy.IsNearMiss(coins, AbilityEconomy.PullCostDefault))
            tip = $"Stuck? {AbilityEconomy.Shortfall(coins, AbilityEconomy.PullCostDefault)} more for Pull — clear a category next deal";
        else
            tip = $"Stuck? clear a category next deal for +{AbilityEconomy.CategoryClearDrip} toward abilities";

        if (tip != null)
            PlayFeedbackToast.Ensure()?.Show(tip, 3.0f);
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
