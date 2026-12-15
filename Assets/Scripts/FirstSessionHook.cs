using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// First-session funnel: How-to → Play/Continue → paced tips → early reward beats.
/// Runtime-only UI tweaks so we do not fight prefab ownership elsewhere.
///
/// Intended ~10–12 minute beat sheet (fresh save):
/// 0:00 How-to (3 pages) → LET'S PLAY
/// 0:30 L1 deal + stack tip → foundation → first clear (+coins)
/// 3:00 L1 win (+10) → KEEP GOING · L2
/// 3:30 L2 topics tip → clear → win (+5)
/// First jam → STUCK — NOT BEATEN / RETRY DEAL (celebration panels → PR #9)
/// Relaunch → Welcome back CONTINUE (once; covers howto-done / zero-wins)
/// 7:00 L3 clear → ability spend cue + refund (modifiers stay on OnboardingTipSystem + #3)
/// 9:00 L5 clear → denser-board ability cue; early session through win 4 (KEEP GOING · L5)
/// Defer mid-hand juice / SoftIdleHint / stock recycle to PR #3; celebration panels to #9.
/// </summary>
public class FirstSessionHook : MonoBehaviour
{
    public static FirstSessionHook Instance { get; private set; }

    public const string TipFirstWin = "fs_first_win";
    public const string TipFirstClear = "fs_first_clear";
    public const string TipFirstFoundation = "fs_first_foundation";
    public const string TipStock = "fs_stock";
    public const string TipStack = "fs_stack";
    public const string TipAbility = "fs_ability";
    public const string TipMapHint = "fs_map_hint";
    public const string TipSecondWin = "fs_second_win";
    public const string TipThirdWin = "fs_third_win";
    public const string TipFourthWin = "fs_fourth_win";
    public const string TipDailyUnlock = "fs_daily_unlock";
    public const string TipJournal = "fs_journal";
    public const string TipAbilityUsed = "fs_ability_used";
    public const string TipMysteryReveal = "fs_mystery_reveal";
    public const string TipAtlasOpen = "fs_atlas_open";
    public const string TipFirstUndo = "fs_first_undo";
    public const string TipFirstRestart = "fs_first_restart";
    public const string TipHalfBoard = "fs_half_board";
    public const string TipMoveStreak = "fs_move_streak";
    public const string TipHintUsed = "fs_hint_used";
    public const string TipReturnMenu = "fs_return_menu";
    public const string TipStockRecycle = "fs_stock_recycle";
    public const string TipCardReveal = "fs_card_reveal";
    public const string TipEmptyColumn = "fs_empty_column";
    public const string TipFirstLoss = "fs_first_loss";
    public const string TipSessionReturn = "fs_session2_return";
    public const string TipAbilityL3 = "fs_ability_l3";
    public const string TipAbilityL5 = "fs_ability_l5";

    private MainMenuManager menu;
    private Coroutine stockTipRoutine;
    private bool mapButtonBuilt;
    private bool idleHintFired;
    private int idleLevelIndex = -1;
    private int halfBoardTipLevel = -1;
    private int movesSinceDeal;

    public static FirstSessionHook Ensure(MainMenuManager menuManager)
    {
        if (Instance != null)
        {
            Instance.menu = menuManager;
            return Instance;
        }

        GameObject go = new GameObject("FirstSessionHook");
        Instance = go.AddComponent<FirstSessionHook>();
        Instance.menu = menuManager;
        DontDestroyOnLoad(go);
        return Instance;
    }

    public bool IsFreshSave()
    {
        if (ProgressionManager.Instance == null) return true;
        SaveData save = ProgressionManager.Instance.GetSaveData();
        if (save == null) return true;
        return save.campaignWins == 0 && save.lastUnlockedLevelIndex <= 0;
    }

    public bool IsEarlySession()
    {
        if (ProgressionManager.Instance == null) return true;
        SaveData save = ProgressionManager.Instance.GetSaveData();
        // Cover through win 4 KEEP GOING · L5 + L5 ability unlock coaching (wins increments before victory UI).
        return save == null || save.campaignWins < 5;
    }

    /// <summary>Boot: optionally show How to Play, then leave the player one tap from a deal.</summary>
    public void BeginMenuFlow()
    {
        RefreshPlayButton();
        EnsureMapShortcut();
        RefreshDailyVisibility();

        if (HowToPlayOverlay.ShouldAutoShow())
        {
            HowToPlayOverlay.Ensure()?.ShowFirstRun(closed: OnHowToPlayClosed);
        }
        else if (IsFreshSave())
        {
            PlayFeedbackToast.Ensure()?.Show("Tap PLAY — Level 1 deals. Stack by topic.", 2.6f);
        }
        else
        {
            TrySecondSessionReturnToast();
        }
    }

    /// <summary>
    /// Returning player (howto done, at least one win) — one warm CONTINUE nudge.
    /// Distinct from mid-session TipReturnMenu so relaunch still feels welcomed.
    /// </summary>
    private void TrySecondSessionReturnToast()
    {
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.HasSeenTip(TipSessionReturn)) return;
        int wins = ProgressionManager.Instance.GetCampaignWins();
        int continueIndex = ProgressionManager.Instance.GetContinueLevelIndex();
        if (wins < 1)
        {
            // How-to done, no clears yet — warm the PLAY/CONTINUE tap without a win-gated welcome.
            PlayFeedbackToast.Ensure()?.Show(
                continueIndex <= 0
                    ? "Welcome back — PLAY deals Level 1."
                    : $"Welcome back — CONTINUE · L{continueIndex + 1} picks up your board.",
                2.5f);
            ProgressionManager.Instance.MarkTipSeen(TipSessionReturn);
            PulsePlayButton(holdSeconds: 6.0f, pulseAmount: 0.14f, pulseSpeed: 3.8f);
            return;
        }

        OnboardingTipSystem.Ensure()?.EnqueueTip(TipSessionReturn,
            $"Welcome back — one tap CONTINUE · L{continueIndex + 1} for your next board.",
            0.3f, 2.7f);
        PulsePlayButton(holdSeconds: 6.2f, pulseAmount: 0.14f, pulseSpeed: 3.8f);
    }

    /// <summary>
    /// Keep Daily/Void out of the first-session funnel until they clear one campaign board.
    /// Does not modify DailyChallengeManager — only menu visibility.
    /// </summary>
    public void RefreshDailyVisibility()
    {
        if (menu == null || menu.mainMenuPanel == null) return;
        Transform daily = FindNamed(menu.mainMenuPanel.transform, "DailyChallengeButton");
        if (daily == null) return;

        bool show = ProgressionManager.Instance != null && ProgressionManager.Instance.GetCampaignWins() >= 1;
        bool wasHidden = !daily.gameObject.activeSelf;
        daily.gameObject.SetActive(show);
        // First reveal after campaign win 1 — pulse so Daily does not appear silently.
        if (show && wasHidden && IsEarlySession())
        {
            UIButtonJuice juice = daily.GetComponent<UIButtonJuice>();
            if (juice == null) juice = daily.gameObject.AddComponent<UIButtonJuice>();
            juice.pulseScaleAmount = 0.12f;
            juice.pulseSpeed = 3.4f;
            juice.SetPulse(true);
            StartCoroutine(StopPulseAfter(juice, 4.8f));
        }
    }

    private void OnHowToPlayClosed()
    {
        RefreshPlayButton();
        PulsePlayButton();
        // Soft nudge — do not auto-force a deal (lets them breathe one beat).
        PlayFeedbackToast.Ensure()?.Show("Ready — PLAY deals your first board.", 2.5f);
    }

    private void PulsePlayButton(float holdSeconds = 5.5f, float pulseAmount = 0.1f, float pulseSpeed = 3.2f)
    {
        if (menu == null || menu.mainMenuPanel == null) return;
        Transform play = FindNamed(menu.mainMenuPanel.transform, "PlayButton");
        if (play == null) return;
        UIButtonJuice juice = play.GetComponent<UIButtonJuice>();
        if (juice == null) juice = play.gameObject.AddComponent<UIButtonJuice>();
        juice.pulseScaleAmount = pulseAmount;
        juice.pulseSpeed = pulseSpeed;
        juice.SetPulse(true);
        StartCoroutine(StopPulseAfter(juice, holdSeconds));
    }

    public void RefreshPlayButton()
    {
        if (menu == null || menu.mainMenuPanel == null) return;

        Transform play = FindNamed(menu.mainMenuPanel.transform, "PlayButton");
        if (play == null) return;

        TextMeshProUGUI label = play.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label == null) return;

        int continueIndex = ProgressionManager.Instance != null
            ? ProgressionManager.Instance.GetContinueLevelIndex()
            : 0;
        int wins = ProgressionManager.Instance != null
            ? ProgressionManager.Instance.GetCampaignWins()
            : 0;

        if (wins <= 0 && continueIndex <= 0)
            label.text = "PLAY";
        else
            label.text = $"CONTINUE · L{continueIndex + 1}";

        Transform map = FindNamed(menu.mainMenuPanel.transform, "MapButton");
        if (map != null)
        {
            TextMeshProUGUI mapLabel = map.GetComponentInChildren<TextMeshProUGUI>(true);
            if (mapLabel != null)
                mapLabel.text = wins <= 0 ? "BROWSE MAP" : "CONSTELLATION MAP";
        }

        Transform sub = FindNamed(menu.mainMenuPanel.transform, "SubTitleText");
        if (sub != null)
        {
            TextMeshProUGUI subLabel = sub.GetComponent<TextMeshProUGUI>();
            if (subLabel != null)
            {
                subLabel.text = wins <= 0
                    ? "Stack by topic. Clear the sky. One tap to deal."
                    : (wins < 5
                        ? "Stars bank coins. KEEP GOING deals the next board."
                        : "Master the cards, master the facts");
            }
        }
    }

    private void EnsureMapShortcut()
    {
        if (mapButtonBuilt || menu == null || menu.mainMenuPanel == null) return;

        // PR #3 already spawns MapButton from the Play prefab clone — do not double up.
        if (FindNamed(menu.mainMenuPanel.transform, "MapButton") != null
            || FindNamed(menu.mainMenuPanel.transform, "ConstellationMapButton") != null)
        {
            mapButtonBuilt = true;
            return;
        }

        mapButtonBuilt = true;
    }

    public void NotifyLevelStarted(LevelData level, int levelIndex)
    {
        if (level == null) return;
        OnboardingTipSystem.Ensure();
        idleHintFired = false;
        idleLevelIndex = levelIndex;
        halfBoardTipLevel = -1;
        movesSinceDeal = 0;

        if (levelIndex == 0 && IsEarlySession())
        {
            // Short so the stock tip can own the lane before PR #3 soft-idle (~5s).
            OnboardingTipSystem.Instance.EnqueueTip(TipStack,
                "Same topic stacks — Science on Science. Empty columns take any card.",
                0.55f, 2.2f);
            if (stockTipRoutine != null) StopCoroutine(stockTipRoutine);
            stockTipRoutine = StartCoroutine(DelayedStockTip());
        }
        else if (levelIndex == 1 && IsEarlySession())
        {
            // L3+ modifiers (cap / mystery / locks) stay on OnboardingTipSystem + PR #3 kickoffs.
            OnboardingTipSystem.Instance.EnqueueTip("fs_l2_pace",
                "Diverse topics joined — clear a full set to restore Atlas facts.",
                0.7f, 2.7f);
        }

        // Abilities wait until after the first clear — L1 stays on stack/foundation/clear.
        // L3/L5 wins own a dedicated spend-cue tip — skip mid-hand TipAbility on those boards.
        // Relative gap after L1 stack / L2 pace tip when those are already queued.
        if (levelIndex != 2 && levelIndex != 4)
            TryTeachAbilities(delay: levelIndex <= 1 ? 2.0f : 1.3f);
    }

    private void TryTeachAbilities(float delay)
    {
        if (!IsEarlySession() || ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.GetCoins() < 5) return;
        if (ProgressionManager.Instance.HasSeenTip(TipAbility)) return;
        // Gate: only after first category clear (or a prior win) so L1 isn't ability spam.
        if (!ProgressionManager.Instance.HasSeenTip(TipFirstClear)
            && ProgressionManager.Instance.GetCampaignWins() < 1)
            return;

        OnboardingTipSystem.Ensure()?.EnqueueTip(TipAbility,
            "Coins buy Sight, Pull, or Nebula — failed casts refund.",
            delay, 3.1f);
        StartCoroutine(PulseAbilityBarAfter(delay + 0.15f, requireEarly: true));
    }

    private IEnumerator PulseAbilityBarAfter(float delay, bool requireEarly = true)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (requireEarly && !IsEarlySession()) yield break;
        if (AbilitySystem.Instance == null) yield break;
        foreach (var slot in AbilitySystem.Instance.abilities)
        {
            if (slot?.buttonJuice != null)
            {
                slot.buttonJuice.SetPulse(true);
                StartCoroutine(StopPulseAfter(slot.buttonJuice, 4.2f));
            }
        }
    }

    public void NotifyMoveMade(SolitaireManager manager)
    {
        if (!IsEarlySession() || manager == null) return;
        movesSinceDeal++;
        // No move-streak toast — PR #3 owns mid-hand juice; keep this path for half-board only.
        NotifyBoardProgress(manager);
    }

    public void NotifyBoardProgress(SolitaireManager manager)
    {
        if (!IsEarlySession() || manager == null) return;
        // Only L1 — later boards already have clear / near-clear juice from PR #3.
        if (idleLevelIndex != 0) return;
        if (manager.totalCardsInCurrentGame <= 0) return;
        if (halfBoardTipLevel == idleLevelIndex) return;

        float pct = (float)manager.completedCardsCount / manager.totalCardsInCurrentGame;
        if (pct < 0.48f) return;

        halfBoardTipLevel = idleLevelIndex;
        OnboardingTipSystem.Ensure()?.EnqueueTip(TipHalfBoard + "_" + idleLevelIndex,
            "Halfway — finish the board to light the stars.",
            0.15f, 2.35f);
    }

    public void NotifyUndo()
    {
        if (!IsEarlySession()) return;
        // Delay past PR #3's short "Undone" micro-toast (~0.7s).
        OnboardingTipSystem.Ensure()?.EnqueueTip(TipFirstUndo,
            "Undo is free — rewind a few moves and keep going.",
            1.0f, 2.55f);
    }

    public void NotifyRestart()
    {
        if (!IsEarlySession()) return;
        // Delay past PR #3's "Fresh deal — same stars" micro-toast (~1.5s).
        OnboardingTipSystem.Ensure()?.EnqueueTip(TipFirstRestart,
            "Fresh solvable deal — RETRY DEAL is always fair.",
            1.6f, 2.45f);
    }

    private IEnumerator DelayedStockTip()
    {
        // Ahead of PR #3 soft-idle (~5s on L1) so stock teach ends before Hint/recycle pulse.
        yield return new WaitForSecondsRealtime(3.25f);
        stockTipRoutine = null;
        if (!IsEarlySession() || idleHintFired) yield break;
        OnboardingTipSystem.Ensure()?.EnqueueTip(TipStock,
            "Stuck? Tap the stock — Waste plays to foundations or columns.",
            0f, 1.55f);
    }

    /// <summary>
    /// Called when PR #3 SoftIdleHint fires. PR #3 owns the Hint pulse — we only
    /// mark the early-session idle beat so tip ids stay consistent.
    /// </summary>
    public void NotifySoftIdleHint()
    {
        if (!IsEarlySession() || idleHintFired) return;
        if (idleLevelIndex > 3) return;

        idleHintFired = true;
        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.MarkTipSeen("fs_idle_hint");
        // PR #3 SoftIdleHint already pulses HintButton — avoid double juice.
    }

    /// <summary>Explicit Hint tap (not quiet SoftIdleHint).</summary>
    public void NotifyHintUsed()
    {
        if (!IsEarlySession()) return;
        // Past PR #3 hint highlight settle; SoftIdleHint stays visual-only.
        OnboardingTipSystem.Ensure()?.EnqueueTip(TipHintUsed,
            "Hints are free — follow the glow when columns jam.",
            0.9f, 2.35f);
    }

    /// <summary>Back on the main menu during the opening hour — keep the continue loop warm.</summary>
    public void NotifyReturnedToMenu()
    {
        if (!IsEarlySession()) return;
        if (ProgressionManager.Instance == null) return;
        int wins = ProgressionManager.Instance.GetCampaignWins();
        if (wins <= 0) return;
        // Cold relaunch: BeginMenuFlow owns TipSessionReturn first — skip until that tip is spent.
        if (!ProgressionManager.Instance.HasSeenTip(TipSessionReturn))
            return;

        int continueIndex = ProgressionManager.Instance.GetContinueLevelIndex();
        OnboardingTipSystem.Ensure()?.EnqueueTip(TipReturnMenu,
            $"CONTINUE · L{continueIndex + 1} — one tap back to the board.",
            0.25f, 2.35f);
        PulsePlayButton();
    }

    public void NotifyMapOpened()
    {
        if (!IsEarlySession()) return;
        OnboardingTipSystem.Ensure()?.EnqueueTip(TipMapHint,
            "Tap a lit node to jump — CONTINUE still deals your frontier.",
            0.28f, 2.45f);
    }

    /// <summary>Legacy tick kept for safety if SoftIdleHint path is unavailable.</summary>
    public void TickPlayIdle(SolitaireManager manager)
    {
        if (!IsEarlySession() || idleHintFired || manager == null) return;
        if (idleLevelIndex > 3) return;
        if (manager.LastInteractionUnscaledTime <= 0f) return;

        float idle = Time.unscaledTime - manager.LastInteractionUnscaledTime;
        if (idle < 14f) return;

        NotifySoftIdleHint();
    }

    public void NotifyStockDrawn()
    {
        // They found the stock — skip the delayed stock tip and reset idle clock via move accounting.
        if (stockTipRoutine != null)
        {
            StopCoroutine(stockTipRoutine);
            stockTipRoutine = null;
        }
        bool firstDraw = ProgressionManager.Instance == null || !ProgressionManager.Instance.HasSeenTip(TipStock);
        if (ProgressionManager.Instance != null && firstDraw)
            ProgressionManager.Instance.MarkTipSeen(TipStock);
        if (firstDraw && IsEarlySession())
        {
            OnboardingTipSystem.Ensure()?.EnqueueTip("fs_stock_drawn",
                "Good draw — play Waste onto a matching column or START.",
                0.2f, 2.5f);
        }
    }

    public void NotifyStockRecycled()
    {
        // PR #3 owns stock-empty / stock-refreshed tension cues — no duplicate tip.
    }

    public void NotifyTableauCardRevealed()
    {
        if (!IsEarlySession()) return;
        // Wait until L1 stack tip has owned the lane — don't interrupt the first teach.
        if (ProgressionManager.Instance != null && !ProgressionManager.Instance.HasSeenTip(TipStack)
            && idleLevelIndex == 0)
            return;
        OnboardingTipSystem.Ensure()?.EnqueueTip(TipCardReveal,
            "Card revealed — clearing columns uncovers buried cards.",
            0.25f, 2.3f);
    }

    public void NotifyEmptyColumnPark()
    {
        if (!IsEarlySession()) return;
        // TipStack already teaches empty columns on L1 — reinforce from L2+.
        if (idleLevelIndex <= 0) return;
        if (ProgressionManager.Instance != null && !ProgressionManager.Instance.HasSeenTip(TipStack))
            return;
        OnboardingTipSystem.Ensure()?.EnqueueTip(TipEmptyColumn,
            "Empty column parked — any card or stack can start a new run.",
            0.2f, 2.4f);
    }

    private IEnumerator StopPulseAfter(UIButtonJuice juice, float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (juice != null) juice.SetPulse(false);
    }

    public void NotifyFoundationStarted()
    {
        if (!IsEarlySession()) return;
        // Delay past PR #3's short "Foundation: {topic}" micro-toast.
        OnboardingTipSystem.Ensure()?.EnqueueTip(TipFirstFoundation,
            "START locked in — dump that topic onto it in any order.",
            1.35f, 2.9f);
    }

    public void NotifyMysteryRevealed()
    {
        // OnboardingTipSystem tip_mystery + PR #3 lesson kickoff own mystery teach.
    }

    public void NotifyAtlasOpened()
    {
        if (!IsEarlySession()) return;
        int facts = CollectionManager.Instance != null ? CollectionManager.Instance.GetDiscoveredCount() : 0;
        if (facts <= 0)
        {
            OnboardingTipSystem.Ensure()?.EnqueueTip(TipAtlasOpen,
                "Clear a full topic on the board to restore facts here.",
                0.2f, 2.6f);
        }
        else
        {
            OnboardingTipSystem.Ensure()?.EnqueueTip(TipAtlasOpen,
                $"Atlas open — {facts} facts restored. Keep clearing topics.",
                0.2f, 2.6f);
        }
    }

    public void NotifyAbilityUsed(string abilityName)
    {
        if (!IsEarlySession()) return;
        // Only after TipAbility has taught the bar — PR #3 already toasts the ability name.
        if (ProgressionManager.Instance != null && !ProgressionManager.Instance.HasSeenTip(TipAbility))
            return;
        // Past PR #3 ability-name toast (~1.75s).
        OnboardingTipSystem.Ensure()?.EnqueueTip(TipAbilityUsed,
            "Ability spent — cast again when the board jams.",
            2.0f, 2.45f);
    }

    public void NotifyCategoryCleared(int factsJustFound)
    {
        if (!IsEarlySession()) return;

        bool first = ProgressionManager.Instance == null || !ProgressionManager.Instance.HasSeenTip(TipFirstClear);
        if (first)
        {
            int bonus = 5;
            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.MarkTipSeen(TipFirstClear);
                ProgressionManager.Instance.AddCoins(bonus);
                RefreshCoinDisplays();
            }
            // Delay past PR #3 clearMsg (~2.25s) / foundation-unlock micros.
            // Queue delays are sequential (after prior tip ends + 0.45s hold) — use relative gaps.
            OnboardingTipSystem.Ensure()?.EnqueueTip(TipFirstClear + "_toast",
                $"+{bonus} Astral Coins — facts land in the Knowledge Journal.",
                2.75f, 3.0f);
            OnboardingTipSystem.Ensure()?.EnqueueTip(TipJournal,
                "Knowledge Journal is filling — open it anytime from the menu.",
                0.8f, 2.6f);
            // L3/L5 wins own the spend-cue tip — don't queue TipAbility on those boards.
            if (idleLevelIndex != 2 && idleLevelIndex != 4)
                TryTeachAbilities(delay: 0.9f);
        }
        // No "Archive growing" toast — PR #3 clearMsg already celebrates the clear.

        SolitaireManager board = Object.FindAnyObjectByType<SolitaireManager>();
        if (board != null) NotifyBoardProgress(board);
    }

    /// <summary>Extra early-session coin spikes on top of star payout. Returns bonus coins granted.</summary>
    public int GrantEarlyWinBonus(int levelIndex, int stars)
    {
        if (ProgressionManager.Instance == null) return 0;
        if (levelIndex < 0) return 0; // leave Daily/Void alone

        int winsBefore = ProgressionManager.Instance.GetCampaignWins();
        ProgressionManager.Instance.RegisterCampaignWin();
        int winsAfter = winsBefore + 1;

        int bonus = 0;
        // Delay past PR #3 star-tier toast (~2.65s) so bonus copy owns the next lane.
        const float winTipDelay = 3.0f;
        if (winsAfter == 1)
        {
            bonus = 10;
            OnboardingTipSystem.Ensure()?.EnqueueTip(TipFirstWin,
                "First clear! +10 bonus coins — KEEP GOING · L2.",
                winTipDelay, 3.2f);
        }
        else if (winsAfter == 2)
        {
            bonus = 5;
            OnboardingTipSystem.Ensure()?.EnqueueTip(TipSecondWin,
                "Two clears — KEEP GOING · L3. Coins fuel Sight, Pull, Nebula.",
                winTipDelay, 2.85f);
        }
        else if (winsAfter == 3)
        {
            bonus = 5;
            OnboardingTipSystem.Ensure()?.EnqueueTip(TipThirdWin,
                "Three clears — peek CONSTELLATION MAP from the menu anytime.",
                winTipDelay, 2.85f);
        }
        else if (winsAfter == 4)
        {
            bonus = 3;
            OnboardingTipSystem.Ensure()?.EnqueueTip(TipFourthWin,
                "Four clears — denser remixes ahead. KEEP GOING · L5.",
                winTipDelay, 2.75f);
        }
        else if (levelIndex <= 5 && stars >= 3)
        {
            bonus = 2; // tiny mastery sugar for early 3★
        }

        if (bonus > 0)
        {
            ProgressionManager.Instance.AddCoins(bonus);
            RefreshCoinDisplays();
        }

        // Reveal Daily after the first campaign clear so the opening hour stays on-rail.
        RefreshDailyVisibility();
        bool queuedWinTip = winsAfter >= 1 && winsAfter <= 4;
        if (winsAfter == 1)
        {
            // Relative gap after TipFirstWin (queue is sequential).
            OnboardingTipSystem.Ensure()?.EnqueueTip(TipDailyUnlock,
                "Daily Archive is on the menu — same puzzle worldwide today.",
                1.6f, 2.6f);
        }

        // Ability unlock beats on L3 / L5 clears — spend cue only, no modifier teach (#3 owns those).
        // Relative when a win tip is already queued; absolute past star toast when not.
        float abilityDelay = queuedWinTip ? 1.5f : (winTipDelay + 2.0f);
        TryAbilityUnlockMoment(levelIndex, abilityDelay);

        return bonus;
    }

    /// <summary>
    /// After clearing L3 or L5, pulse the ability bar with a spend cue.
    /// Skips if they already burned TipAbilityUsed; does not restate mystery/locks/cap.
    /// </summary>
    private void TryAbilityUnlockMoment(int levelIndex, float delay)
    {
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.GetCoins() < 5) return;
        // Already casting — no need to re-unlock the bar.
        if (ProgressionManager.Instance.HasSeenTip(TipAbilityUsed)) return;

        string tipId;
        string message;
        if (levelIndex == 2)
        {
            tipId = TipAbilityL3;
            // Spend cue only — tip_mystery / tip_capacity stay on OnboardingTipSystem + #3.
            // Include refund here when TipAbility was skipped mid-hand on L3.
            message = "Abilities ready — spend coins on Sight, Pull, or Nebula (failed casts refund).";
        }
        else if (levelIndex == 4)
        {
            tipId = TipAbilityL5;
            // Refund already taught on TipAbility / TipAbilityL3 — keep L5 to denser-board spend cue.
            message = "Abilities scale up — Sight / Pull / Nebula unstick denser boards.";
        }
        else
        {
            return;
        }

        if (ProgressionManager.Instance.HasSeenTip(tipId)) return;

        // Ensure the generic teach tip is marked so we do not double-queue TipAbility later.
        if (!ProgressionManager.Instance.HasSeenTip(TipAbility))
            ProgressionManager.Instance.MarkTipSeen(TipAbility);

        OnboardingTipSystem.Ensure()?.EnqueueTip(tipId, message, delay, 3.1f);
        // L5 may land after early-session ends — still pulse the bar.
        StartCoroutine(PulseAbilityBarAfter(delay + 0.15f, requireEarly: false));
    }

    /// <summary>True until the first early-session stuck board is handled.</summary>
    public bool IsFirstLossPending()
    {
        if (!IsEarlySession() || ProgressionManager.Instance == null) return false;
        return !ProgressionManager.Instance.HasSeenTip(TipFirstLoss);
    }

    /// <summary>Title/sub for the first stuck board (panel only — celebration UI stays on PR #9).</summary>
    public bool TryGetFirstLossPanelCopy(out string title, out string sub, bool canUndo, bool canAbility)
    {
        title = null;
        sub = null;
        if (!IsFirstLossPending()) return false;
        // Campaign board only — Daily/Void keep default game-over copy.
        SolitaireManager board = Object.FindAnyObjectByType<SolitaireManager>();
        int idx = board != null && board.levelManager != null ? board.levelManager.currentLevelIndex : -1;
        if (idx < 0) return false;

        title = "STUCK — NOT BEATEN";
        if (canUndo)
            sub = "Undo is free — rewind a few moves, or hit RETRY DEAL for a fresh solvable board.";
        else if (canAbility)
            sub = "Try Sight / Pull / Nebula, or hit RETRY DEAL — every deal is solvable.";
        else
            sub = "Hit RETRY DEAL for a fresh solvable board. Next clear funds abilities.";
        return true;
    }

    /// <summary>First stuck board toast — call after panel copy so TipFirstLoss marks once.</summary>
    public void NotifyGameOver(SolitaireManager manager)
    {
        if (!IsFirstLossPending()) return;
        // Campaign only — leave Daily/Void loss copy alone.
        int idx = manager != null && manager.levelManager != null ? manager.levelManager.currentLevelIndex : -1;
        if (idx < 0) return;

        ProgressionManager.Instance.MarkTipSeen(TipFirstLoss);
        bool canUndo = manager != null && manager.solitaireHistory != null && manager.solitaireHistory.CanUndo;
        int coins = ProgressionManager.Instance.GetCoins();
        bool canAbility = coins >= 5;
        string tip;
        if (canUndo)
            tip = "First jam is normal — Undo a few moves, or hit RETRY DEAL for a fresh solvable board.";
        else if (canAbility)
            tip = "First jam is normal — try Sight / Pull / Nebula, or hit RETRY DEAL for a fresh board.";
        else
            tip = "First jam is normal — hit RETRY DEAL for a fresh solvable board. Next clear funds abilities.";
        // Delay past game-over panel settle (generic toast skipped on first jam); leave celebration UI to #9.
        OnboardingTipSystem.Ensure()?.EnqueueTip(TipFirstLoss + "_toast", tip, 0.8f, 2.85f);
    }

    public void DecorateVictory(int stars, int baseCoins, int bonusCoins)
    {
        // PR #3 already toasts star tier + base coins — only layer the bonus / continue nudge.
        if (!IsEarlySession() && bonusCoins <= 0) return;
        StartCoroutine(DeferredVictoryBonusToast(stars, bonusCoins));
    }

    private IEnumerator DeferredVictoryBonusToast(int stars, int bonusCoins)
    {
        // PR #3 already toasts star tier + coins. Win tips (1–4) already name the bonus + KEEP GOING.
        // Only nudge when there was no win-tip bonus copy to carry the lane.
        yield return new WaitForSecondsRealtime(3.0f);
        if (bonusCoins > 0) yield break;
        if (IsEarlySession())
        {
            int next = ProgressionManager.Instance != null
                ? ProgressionManager.Instance.GetContinueLevelIndex() + 1
                : 2;
            PlayFeedbackToast.Ensure()?.Show($"Tap KEEP GOING · L{next} — unlocked.", 2.3f);
        }
    }

    private static void RefreshCoinDisplays()
    {
        AbilitySystem.Instance?.UpdateHUDCoins();
        foreach (var display in Object.FindObjectsByType<CoinDisplayUI>(FindObjectsInactive.Include))
            display?.Refresh();
    }

    private static Transform FindNamed(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindNamed(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }
}
