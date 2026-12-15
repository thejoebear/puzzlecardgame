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
        Debug.Log($"Level initialization: Solvable={solvable} in {attempts} attempts ({sw.ElapsedMilliseconds}ms).");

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
    public SolitairePlayState(SolitaireManager manager) : base(manager) { }

    public override void Update()
    {
        manager.CheckWinCondition();
        // CheckGameOver is called inside UpdateMoveCountText in manager, 
        // which is fine as long as manager knows it's in PlayState.
    }
}

public class SolitaireWinState : SolitaireStateBase
{
    private bool rewardsGranted;

    public SolitaireWinState(SolitaireManager manager) : base(manager) { }

    public override void Enter()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelWin();

        // Gather all cards and play the celestial sequence
        if (CelestialVFXManager.Instance != null && manager.activeLevel != null)
        {
            List<Transform> cards = manager.GetAllCardTransforms();
            CelestialVFXManager.Instance.PlayWinConstellation(cards, manager.activeLevel.constellationShape);
        }

        if (manager.victoryPanel != null && !manager.victoryPanel.activeSelf)
        {
            // Delay the victory panel slightly to allow the sequence to be seen
            manager.StartCoroutine(DelayedVictoryPanel());
        }
    }

    private IEnumerator DelayedVictoryPanel()
    {
        float delay = 2.0f;
        if (CelestialVFXManager.Instance != null) delay = CelestialVFXManager.Instance.winSequenceDelay;
        yield return new WaitForSeconds(delay);

        manager.victoryPanel.SetActive(true);
        if (manager.winParticles != null) manager.winParticles.Play();
        
        int stars = 0;
        if (manager.activeLevel != null)
        {
            if (manager.moveCount <= manager.activeLevel.threeStarMoves) stars = 3;
            else if (manager.moveCount <= manager.activeLevel.twoStarMoves) stars = 2;
            else stars = 1;
        }

        int levelIndex = manager.levelManager != null ? manager.levelManager.currentLevelIndex : -2;
        bool firstClear = false;
        bool bossNode = false;
        int prevStars = 0;
        int starImprove = 0;

        string levelName = manager.activeLevel != null ? manager.activeLevel.levelName : null;
        bossNode = AbilityEconomy.IsBossLevel(levelName, levelIndex);

        if (levelIndex >= 0 && ProgressionManager.Instance != null)
        {
            prevStars = ProgressionManager.Instance.GetStars(levelIndex);
            firstClear = prevStars <= 0;
        }

        bool isCampaign = levelIndex >= 0;
        int coinsEarned = AbilityEconomy.WinPayout(stars, prevStars, isCampaign, bossNode, out starImprove);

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
            if (AbilitySystem.Instance != null)
                AbilitySystem.Instance.UpdateHUDCoins();
        }

        if (levelIndex == -1)
        {
            PlayerPrefs.SetInt("DailyArchive_" + DateTime.Today.ToString("yyyyMMdd"), 1);
            PlayerPrefs.Save();
        }

        if (CelestialVFXManager.Instance != null)
        {
            CelestialVFXManager.Instance.RefreshBackgroundStars();
        }

        manager.ShowVictoryUI(stars, coinsEarned);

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
        else if (spent <= 0 && coinsEarned > 0)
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
    }
}

public class SolitaireGameOverState : SolitaireStateBase
{
    public SolitaireGameOverState(SolitaireManager manager) : base(manager) { }

    public override void Enter()
    {
        if (manager.gameOverPanel != null && !manager.gameOverPanel.activeSelf)
        {
            manager.gameOverPanel.SetActive(true);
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
}
