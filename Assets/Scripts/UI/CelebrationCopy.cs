using UnityEngine;

/// <summary>
/// Central win/lose celebration strings — easy to iterate without touching juice VFX.
/// </summary>
public static class CelebrationCopy
{
    public static string VictoryHeadline(int stars, bool isDaily, bool isBoss, bool hasNext)
    {
        if (isDaily)
            return stars >= 3 ? "DAILY PERFECT" : (stars == 2 ? "DAILY CLEARED" : "DAILY SURVIVED");
        if (isBoss)
            return stars >= 3 ? "APEX ALIGNED" : (stars == 2 ? "APEX CLEARED" : "APEX SURVIVED");
        if (!hasNext)
            return stars >= 3 ? "SAGA MASTERED" : "SAGA COMPLETE";
        return stars >= 3
            ? "PERFECT ALIGNMENT"
            : (stars == 2 ? "CONSTELLATION CLEARED" : "VOYAGE COMPLETE");
    }

    public static string StarGrade(int stars)
    {
        return stars switch
        {
            3 => "Perfect clear",
            2 => "Strong clear",
            1 => "Cleared",
            _ => "Complete"
        };
    }

    public static string StarGlyphs(int stars)
    {
        stars = Mathf.Clamp(stars, 0, 3);
        return new string('★', stars) + new string('☆', 3 - stars);
    }

    public static string BestLine(int stars, int previousBestStars)
    {
        if (previousBestStars <= 0 && stars > 0)
            return "First clear on this node";
        if (stars > previousBestStars)
            return $"New best — was {StarGlyphs(previousBestStars)}";
        if (stars == previousBestStars && stars > 0)
            return stars >= 3 ? "Matched your best" : "Matched your best — room to climb";
        if (stars < previousBestStars)
            return $"Best remains {StarGlyphs(previousBestStars)} — chase it";
        return null;
    }

    public static string ContinueLabel(bool isDaily, bool isBoss, bool hasNext, int stars, string nextShortName)
    {
        if (isDaily) return "TO THE MAP";
        if (!hasNext) return "RETURN TO MAP";
        if (isBoss) return "NEXT CONSTELLATION";
        if (string.IsNullOrEmpty(nextShortName)) return "NEXT VOYAGE";
        return stars >= 3 ? $"ONWARD: {nextShortName}" : $"NEXT: {nextShortName}";
    }

    public static string ReplayLabel(bool isDaily, int stars, int previousBestStars)
    {
        if (isDaily) return "REPLAY DAILY";
        if (stars < 3 || stars < previousBestStars) return "CHASE STARS";
        return "REPLAY";
    }
}
