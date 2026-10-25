using UnityEngine;

public enum CardCategory
{
    Science,
    History,
    Geography,
    Arts,
    Nature,
    Technology,
    Mythology,
    Literature,
    Music
}

public enum AnomalyType
{
    None,
    Supernova,  // Reveals neighbors when played
    Binary,     // Linked to another card
    Nebula      // Obscured until moved
}

[CreateAssetMenu(fileName = "NewCard", menuName = "Solitaire/CardData")]
public class CardData : ScriptableObject
{
    public CardCategory category;
    [Range(1, 13)]
    public int rank;
    [Tooltip("Full atlas / collection fact (discovery key).")]
    [TextArea]
    public string fact;

    [Tooltip("Short line shown on the card face.")]
    [TextArea(1, 2)]
    public string cardFact;

    public Sprite icon;
    public AnomalyType anomaly = AnomalyType.None;

    /// <summary>Text for the card face — prefers short cardFact.</summary>
    public string GetDisplayFact()
    {
        if (!string.IsNullOrWhiteSpace(cardFact)) return cardFact.Trim();
        if (!string.IsNullOrWhiteSpace(fact)) return FactPack.MakeCardText(fact);
        return "";
    }

    /// <summary>Full fact used by the atlas / collection.</summary>
    public string GetAtlasFact()
    {
        if (!string.IsNullOrWhiteSpace(fact)) return fact.Trim();
        return (cardFact ?? "").Trim();
    }

    public string GetRankString()
    {
        switch (rank)
        {
            case 1: return "A";
            case 11: return "J";
            case 12: return "Q";
            case 13: return "K";
            default: return rank.ToString();
        }
    }

    /// <summary>
    /// Rank label for the card face. When order matters, prefer clear numbers over A/J/Q/K.
    /// </summary>
    public string GetPlayRankLabel(bool orderMatters)
    {
        if (rank == 1)
            return orderMatters ? "1 · START" : "TOPIC";
        if (orderMatters)
            return rank.ToString();
        return GetRankString();
    }

    public bool IsSameColorGroup(CardCategory other)
    {
        // Define groups: Science & History (Red?), Geography & Arts (Black?)
        bool thisInGroup1 = (category == CardCategory.Science || category == CardCategory.History);
        bool otherInGroup1 = (other == CardCategory.Science || other == CardCategory.History);
        return thisInGroup1 == otherInGroup1;
    }
}
