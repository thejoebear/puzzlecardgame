using UnityEngine;

public abstract class AbilityEffect : ScriptableObject
{
    public string abilityName;
    [TextArea]
    public string description;
    public Sprite icon;

    [Header("Economy")]
    [Tooltip("Astral Coin cost to cast. Sight is cheap info; Nebula is the premium bend.")]
    public int coinCost = 5;

    [Tooltip("Short line shown on cast so the player knows what just happened.")]
    public string castHint;

    public int GetCoinCost(int fallback = 5)
    {
        return coinCost > 0 ? coinCost : fallback;
    }

    public string DisplayName =>
        string.IsNullOrEmpty(abilityName) ? GetType().Name.Replace("Ability", "") : abilityName;

    public string GetCastMessage()
    {
        if (!string.IsNullOrEmpty(castHint)) return castHint;
        if (!string.IsNullOrEmpty(abilityName)) return abilityName;
        return DisplayName;
    }

    public abstract void Execute(SolitaireManager manager, AbilitySystem system);
}
