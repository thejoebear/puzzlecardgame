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

    public static bool IsBossLevel(string levelName, int levelIndex)
    {
        if (levelIndex >= 0 && (levelIndex % 10) == 9) return true;
        if (string.IsNullOrEmpty(levelName)) return false;
        return levelName.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0
            || levelName.IndexOf("Final Star", System.StringComparison.OrdinalIgnoreCase) >= 0
            || levelName.IndexOf("Apex", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
