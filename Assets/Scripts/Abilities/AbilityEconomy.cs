using UnityEngine;

/// <summary>
/// Shared Astral Coin pacing knobs. Ability asset <see cref="AbilityEffect.coinCost"/> still wins per cast.
/// </summary>
public static class AbilityEconomy
{
    public const int StarterCoins = 5;
    public const int CoinsPerStar = 5;
    public const int FirstClearBonus = 5;
    public const int BossBonus = 10;
    public const int CategoryClearDrip = 1;
    public const int RevisitConsolation = 2;

    public const int SightCostDefault = 3;
    public const int PullCostDefault = 5;
    public const int NebulaCostDefault = 8;
    public const int NebulaMovesDefault = 5;

    public static int StarPayout(int stars, int previousBestStars, bool isCampaignLevel)
    {
        stars = Mathf.Clamp(stars, 0, 3);
        if (!isCampaignLevel || previousBestStars <= 0)
            return stars * CoinsPerStar;

        int gained = Mathf.Max(0, stars - previousBestStars);
        return gained > 0 ? gained * CoinsPerStar : RevisitConsolation;
    }

    public static int WinPayout(int stars, int previousBestStars, bool isCampaignLevel, bool bossNode, out int starImprove)
    {
        bool firstClear = !isCampaignLevel || previousBestStars <= 0;
        starImprove = (!firstClear && isCampaignLevel) ? Mathf.Max(0, stars - previousBestStars) : 0;

        int total = StarPayout(stars, previousBestStars, isCampaignLevel);
        if (bossNode) total += BossBonus;
        if (firstClear && isCampaignLevel) total += FirstClearBonus;
        return total;
    }

    public static string CoinWord(int amount) => amount == 1 ? "Astral Coin" : "Astral Coins";

    /// <summary>Coins short of a cost (0 when affordable).</summary>
    public static int Shortfall(int wallet, int cost) => Mathf.Max(0, cost - wallet);

    /// <summary>True when wallet is 1–2 coins short of a cost (category-clear range).</summary>
    public static bool IsNearMiss(int wallet, int cost)
    {
        int shortfall = Shortfall(wallet, cost);
        return wallet > 0 && shortfall > 0 && shortfall <= 2;
    }

    /// <summary>Compact cost glyph for ability bar labels (·N ready, ~N short).</summary>
    public static string CostGlyph(int cost, int wallet)
    {
        if (IsNearMiss(wallet, cost))
            return $"~{Shortfall(wallet, cost)}";
        return $"·{cost}";
    }

    /// <summary>True when wallet just crossed an ability cost threshold.</summary>
    public static bool CrossedCost(int previousCoins, int coins, int cost) =>
        previousCoins >= 0 && previousCoins < cost && coins >= cost;

    /// <summary>
    /// Compact unlock cue after a mid-hand drip (Sight → Pull → Nebula).
    /// Returns null when no new tier opened.
    /// </summary>
    public static string DripUnlockCue(int previousCoins, int coins)
    {
        if (CrossedCost(previousCoins, coins, SightCostDefault))
            return $"Sight ready ({SightCostDefault})";
        if (CrossedCost(previousCoins, coins, PullCostDefault))
            return $"Pull ready ({PullCostDefault})";
        if (CrossedCost(previousCoins, coins, NebulaCostDefault))
            return $"Nebula ready ({NebulaCostDefault})";
        return null;
    }

    /// <summary>Short ability tier line for tips and HUD copy.</summary>
    public static string TierCostsLine() =>
        $"Sight {SightCostDefault} / Pull {PullCostDefault} / Nebula {NebulaCostDefault}";

    /// <summary>Compact wallet readout for cast / drip / victory toasts.</summary>
    public static string WalletCue(int wallet) => $"wallet {wallet}";

    /// <summary>Short bar name for toast strips (Sight / Pull / Nebula).</summary>
    public static string ShortName(AbilityEffect effect)
    {
        if (effect is AstralSightAbility) return "Sight";
        if (effect is GravitationalPullAbility) return "Pull";
        if (effect is NebulaAbility) return "Nebula";
        if (effect == null) return "Ability";
        return effect.DisplayName;
    }

    /// <summary>Cast spend marker using the unicode minus used by toast tone detection.</summary>
    public static string SpendCue(int cost) => $"(−{cost})";

    /// <summary>Refund marker for failed casts (pairs with SpendCue).</summary>
    public static string RefundCue(int amount) => $"+{amount} refunded";

    /// <summary>Stake slip marker for star-drop / warn toasts.</summary>
    public static string SlipCue(int coinsLost) => coinsLost > 0 ? $" (−{coinsLost}c)" : "";

    /// <summary>Warn line when N moves remain before a star (and coin stake) drop.</summary>
    public static string SlipWarn(int movesLeft, int currentStars, int nextStake, int slip)
    {
        string when = movesLeft <= 1 ? "Last move" : $"{movesLeft} moves";
        string core = slip > 0
            ? $"{when} to keep {currentStars}★ — slip costs {slip}c"
            : $"{when} to keep {currentStars}★ — next stake {nextStake}c";
        if (slip >= NebulaCostDefault) core += " · covers Nebula";
        else if (slip >= PullCostDefault) core += " · covers Pull";
        else if (slip >= SightCostDefault) core += " · covers Sight";
        return core;
    }

    public static bool IsBossLevel(string levelName, int levelIndex)
    {
        if (levelIndex >= 0 && (levelIndex % 10) == 9) return true;
        if (string.IsNullOrEmpty(levelName)) return false;
        return levelName.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0
            || levelName.IndexOf("Final Star", System.StringComparison.OrdinalIgnoreCase) >= 0
            || levelName.IndexOf("Apex", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
}

/// <summary>Stable tip ids for Astral Coin / ability teach beats (ProgressionManager.seenTipIds).</summary>
public static class AbilityTips
{
    public const string EconomyIntro = "tip_abilities_economy";
    public const string SightAffordable = "tip_sight_affordable";
    public const string PullAffordable = "tip_pull_affordable";
    public const string NebulaAffordable = "tip_nebula_affordable";
    public const string NearSight = "tip_near_sight";
    public const string NearPull = "tip_near_pull";
    public const string NearNebula = "tip_near_nebula";
    public const string MysteriesSight = "tip_mysteries_sight";
    public const string FirstRefuse = "tip_first_refuse";
    public const string FirstRefund = "tip_first_refund";
    public const string BackInCoins = "tip_back_in_coins";
    public const string CategoryDrip = "tip_category_drip";
    public const string StakeHud = "tip_stake_hud";
    public const string BossStake = "tip_boss_stake";
    public const string FirstClearStake = "tip_first_clear_stake";
    public const string RevisitStake = "tip_revisit_stake";
    public const string StakeNebula = "tip_stake_nebula";
    public const string SpentBudget = "tip_spent_budget";
    public const string CastSight = "tip_cast_sight";
    public const string CastPull = "tip_cast_pull";
    public const string CastNebula = "tip_cast_nebula";
    public const string SightThenPull = "tip_sight_then_pull";
    public const string SightEmpty = "tip_sight_empty";
    public const string PullEmpty = "tip_pull_empty";
    public const string NebulaFirstBurn = "tip_nebula_first_burn";
    public const string NebulaUndo = "tip_nebula_undo";
    public const string NebulaStockSafe = "tip_nebula_stock_safe";
    public const string NebulaStockCost = "tip_nebula_stock_cost";
    public const string NebulaRecycleMove = "tip_nebula_recycle_move";
    public const string NebulaDigStake = "tip_nebula_dig_stake";
    public const string NebulaBoughtTime = "tip_nebula_bought_time";
    public const string NebulaWin = "tip_nebula_win";
    public const string OneStarFloor = "tip_one_star_floor";
    public const string ShopFence = "tip_shop_fence";
}
