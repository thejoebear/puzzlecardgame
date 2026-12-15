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
        // L1 breathes; late campaign nudges sooner when boards are denser
        int idx = manager.levelManager != null ? manager.levelManager.currentLevelIndex : 0;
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
            var shape = manager.activeLevel.constellationShape;
            if (cards != null && cards.Count > 0 && shape != null && shape.Count > 0)
                CelestialVFXManager.Instance.PlayWinConstellation(cards, shape);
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

        int coinsEarned = CelebrationCopy.CoinsFromStars(stars);
        // Boss / page-climax nodes pay a flat bonus so abilities stay funded for harder maps (#3).
        bool bossNode = manager.activeLevel != null && manager.activeLevel.levelName != null &&
            (manager.activeLevel.levelName.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0
             || manager.activeLevel.levelName.IndexOf("Final Star", System.StringComparison.OrdinalIgnoreCase) >= 0
             || manager.activeLevel.levelName.IndexOf("Apex", System.StringComparison.OrdinalIgnoreCase) >= 0);
        if (bossNode) coinsEarned += 10;
        int previousBestStars = 0;

        int earlyBonus = 0;
        if (!rewardsGranted && ProgressionManager.Instance != null)
        {
            rewardsGranted = true;

            if (manager.levelManager != null && manager.levelManager.currentLevelIndex >= 0)
            {
                previousBestStars = ProgressionManager.Instance.GetStars(manager.levelManager.currentLevelIndex);
                ProgressionManager.Instance.UnlockNextLevel(manager.levelManager.currentLevelIndex);
                ProgressionManager.Instance.SaveStars(manager.levelManager.currentLevelIndex, stars);
            }

            // Grant coins for campaign and daily wins (daily previously showed coins without awarding them)
            ProgressionManager.Instance.AddCoins(coinsEarned);
            if (AbilitySystem.Instance != null)
                AbilitySystem.Instance.UpdateHUDCoins();

            // First-session sugar — campaign only; Daily/Void untouched.
            if (manager.levelManager != null)
            {
                MainMenuManager menu = Object.FindAnyObjectByType<MainMenuManager>();
                FirstSessionHook hook = FirstSessionHook.Ensure(menu);
                if (hook != null)
                    earlyBonus = hook.GrantEarlyWinBonus(manager.levelManager.currentLevelIndex, stars);
            }
        }

        if (manager.levelManager != null && manager.levelManager.currentLevelIndex == -1)
        {
            PlayerPrefs.SetInt("DailyArchive_" + DateTime.Today.ToString("yyyyMMdd"), 1);
            PlayerPrefs.Save();
        }

        if (CelestialVFXManager.Instance != null)
        {
            CelestialVFXManager.Instance.RefreshBackgroundStars();
        }

        // Present copy/CTAs first (activates panel) so prefab defaults never flash; then juice particles.
        // StopWinParticles already ran on Enter — only Play after Present.
        if (manager.gameOverPanel != null) manager.gameOverPanel.SetActive(false);
        manager.ShowVictoryUI(stars, coinsEarned + earlyBonus, previousBestStars);
        if (manager.winParticles != null) manager.winParticles.Play();

        if (earlyBonus > 0 || (FirstSessionHook.Instance != null && FirstSessionHook.Instance.IsEarlySession()))
        {
            // First-session owns the post-victory toast lane (bonus copy).
            FirstSessionHook.Instance?.DecorateVictory(stars, coinsEarned, earlyBonus);
        }
        else
        {
            // Campaign hook after the star/coins toast so both read (#3 playability)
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
        if (!firstLoss && !early)
            PlayFeedbackToast.Ensure()?.Show("No legal moves — recover or restart", 2.0f);
        if (CelestialVFXManager.Instance != null)
            CelestialVFXManager.Instance.FadeHUD(1f, 0.2f);

        if (manager.gameOverPanel != null)
        {
            // Always refresh guidance (near-miss / undo / ability) — juice settle-in is separate.
            GameOverPanelController.AttachAndShow(manager.gameOverPanel, manager);
        }
    }
}
