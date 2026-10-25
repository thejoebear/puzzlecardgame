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
        if (CelestialVFXManager.Instance != null)
            CelestialVFXManager.Instance.ClearBossPresentation();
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

        int difficultyIndex = manager.levelManager != null ? manager.levelManager.currentLevelIndex : 0;
        if (manager.activeLevel != null)
            difficultyIndex = manager.activeLevel.ResolveDifficultyIndex(difficultyIndex);
        CampaignDifficulty.Apply(manager, difficultyIndex, manager.activeLevel);

        manager.ApplyGlobalTheme(manager.currentLevelTheme);

        if (manager.moveCountText != null) manager.moveCountText.text = "Moves: 0";

        List<CardData> solveDeck = new List<CardData>(manager.currentDeckPool);
        int attempts = 0;
        bool solvable = false;
        System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();

        int dealSeed = manager.activeLevel != null ? manager.activeLevel.dealSeed : 0;
        if (dealSeed != 0)
        {
            attempts = 1;
            SolitaireSolver.ShuffleWithSeed(solveDeck, dealSeed);
            solvable = SolitaireSolver.FastSimulation(
                solveDeck,
                activeSlotLimit,
                manager.foundationPiles.Length,
                manager.currentDeckPool.Count,
                manager.activeCategorySizes,
                manager.currentDeckPool,
                manager.activeTableauCapacity,
                manager.activeLockedSlots,
                manager.activeFoundationOnlyClear);
            if (!solvable)
            {
                Debug.LogWarning($"[DealSeed] Seed {dealSeed} failed validation; falling back to search.");
                while (!solvable && attempts < 2500)
                {
                    attempts++;
                    manager.ShuffleList(solveDeck);
                    solvable = SolitaireSolver.FastSimulation(
                        solveDeck,
                        activeSlotLimit,
                        manager.foundationPiles.Length,
                        manager.currentDeckPool.Count,
                        manager.activeCategorySizes,
                        manager.currentDeckPool,
                        manager.activeTableauCapacity,
                        manager.activeLockedSlots,
                        manager.activeFoundationOnlyClear);
                }
            }
        }
        else
        {
            while (!solvable && attempts < 2500)
            {
                attempts++;
                manager.ShuffleList(solveDeck);
                solvable = SolitaireSolver.FastSimulation(
                    solveDeck,
                    activeSlotLimit,
                    manager.foundationPiles.Length,
                    manager.currentDeckPool.Count,
                    manager.activeCategorySizes,
                    manager.currentDeckPool,
                    manager.activeTableauCapacity,
                    manager.activeLockedSlots,
                    manager.activeFoundationOnlyClear);
            }
        }
        sw.Stop();
        Debug.Log($"Level initialization: Solvable={solvable} seed={dealSeed} in {attempts} attempts ({sw.ElapsedMilliseconds}ms).");

        manager.completedCardsCount = 0;
        manager.moveCount = 0;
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
        var abilities = manager.GetComponent<AbilitySystem>();
        if (abilities != null)
        {
            var diff = CampaignDifficulty.Evaluate(difficultyIndex, manager.activeLevel);
            abilities.Initialize(manager.activeLevel, diff.astralSightCharges, diff.gravitationalPullCharges, diff.nebulaCharges);
        }
        manager.UpdateMoveCountText();
        manager.RefreshRuleHints();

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

    public override void Enter()
    {
        manager.ResetHintUndoBudgets();
        if (OnboardingTipSystem.Instance != null)
            OnboardingTipSystem.Instance.NotifyLevelStarted(manager.activeLevel);
        var hud = global::UnityEngine.Object.FindAnyObjectByType<ModifierHud>(FindObjectsInactive.Include);
        if (hud != null) hud.ShowForLevel(manager.activeLevel, manager);

        if (manager.activeLevel != null && manager.activeLevel.isBossLevel && CelestialVFXManager.Instance != null)
            CelestialVFXManager.Instance.PlayBossEntrance();
    }

    public override void Update()
    {
        manager.CheckWinCondition();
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
            bool isBoss = manager.activeLevel.isBossLevel;
            if (isBoss) CelestialVFXManager.Instance.PrepareBossWinSequence();
            List<Transform> cards = manager.GetAllCardTransforms();
            CelestialVFXManager.Instance.PlayWinConstellation(cards, manager.activeLevel.constellationShape);
            if (isBoss) CelestialVFXManager.Instance.PlayBossWinBurst();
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
            int threeStar = manager.activeThreeStarMoves > 0 ? manager.activeThreeStarMoves : manager.activeLevel.threeStarMoves;
            int twoStar = manager.activeTwoStarMoves > 0 ? manager.activeTwoStarMoves : manager.activeLevel.twoStarMoves;
            if (manager.moveCount <= threeStar) stars = 3;
            else if (manager.moveCount <= twoStar) stars = 2;
            else stars = 1;
        }

        int coinsEarned = stars * 5;
        bool isBoss = manager.activeLevel != null && manager.activeLevel.isBossLevel;
        if (isBoss) coinsEarned += 25;
        bool isBranch = manager.activeLevel != null && manager.activeLevel.branchFromIndex >= 0;
        if (isBranch) coinsEarned += 15;

        bool isDaily = manager.levelManager.currentLevelIndex == -1;
        if (isDaily) coinsEarned += 10;

        if (!rewardsGranted && ProgressionManager.Instance != null)
        {
            rewardsGranted = true;

            if (manager.levelManager.currentLevelIndex >= 0)
            {
                int idx = manager.levelManager.currentLevelIndex;
                ProgressionManager.Instance.UnlockNextLevel(idx);
                ProgressionManager.Instance.SaveStars(idx, stars);

                if (isBoss)
                {
                    int week = CampaignLevelGenerator.GetWeeklyNumber();
                    int featured = CampaignLevelGenerator.GetWeeklyFeaturedPage();
                    if (idx / 10 == featured)
                        ProgressionManager.Instance.TryClaimWeeklyBossReward(week);
                }
            }

            ProgressionManager.Instance.AddCoins(coinsEarned);
        }

        if (isDaily)
        {
            PlayerPrefs.SetInt("DailyArchive_" + DateTime.Today.ToString("yyyyMMdd"), 1);
            PlayerPrefs.Save();
        }

        ShowNextLevelPacingToast();

        if (CelestialVFXManager.Instance != null)
        {
            CelestialVFXManager.Instance.RefreshBackgroundStars();
        }

        manager.ShowVictoryUI(stars, coinsEarned);
    }

    private void ShowNextLevelPacingToast()
    {
        if (manager.levelManager == null || manager.levelManager.currentLevelIndex < 0) return;
        int next = manager.levelManager.currentLevelIndex + 1;
        // After local 6, main path skips optional branch 7.
        if ((manager.levelManager.currentLevelIndex % 10) == 6) next = manager.levelManager.currentLevelIndex + 2;
        if (manager.levelManager.levels == null || next >= manager.levelManager.levels.Count) return;
        LevelData nextLevel = manager.levelManager.levels[next];
        if (nextLevel == null) return;

        LevelPacingRole role = nextLevel.pacingRole;
        if (nextLevel.recipeId == LevelRecipeId.None)
            role = LevelRecipeCatalog.GetPacingRole(next % 10);

        if (role == LevelPacingRole.Relief || role == LevelPacingRole.Teach)
            RewardToast.Show("Easy clear ahead");
        else if (role == LevelPacingRole.Spike)
            RewardToast.Show("Challenge ahead");
        else if (role == LevelPacingRole.Boss)
            RewardToast.Show("Boss ahead — challenge awaits");
    }
}

public class SolitaireGameOverState : SolitaireStateBase
{
    public SolitaireGameOverState(SolitaireManager manager) : base(manager) { }

    public override void Enter()
    {
        if (manager.gameOverPanel == null) return;

        var controller = manager.gameOverPanel.GetComponent<GameOverPanelController>();
        if (controller == null)
            controller = manager.gameOverPanel.AddComponent<GameOverPanelController>();
        controller.Prepare(manager);
    }
}
