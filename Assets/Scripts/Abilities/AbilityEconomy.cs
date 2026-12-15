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
}
