using UnityEngine;
using System.Collections.Generic;

public static class SolitaireRules
{
    public struct DifficultySettings
    {
        public bool strictSequencing;
        public bool descendingTableau;
        public bool restrictEmptyTableau;
        public Dictionary<CardCategory, int> categorySizes;
    }

    private static DifficultySettings active;

    public static DifficultySettings Active => active;

    public static void SetDifficulty(DifficultySettings settings) => active = settings;

    public static void ClearDifficulty() => active = default;

    public static bool CanMoveToFoundation(CardData card, List<CardData> foundation, CardCategory? foundationCategory)
    {
        if (card == null) return false;

        if (foundation == null || foundation.Count == 0)
            return card.rank == 1;

        if (foundationCategory.HasValue && card.category != foundationCategory.Value)
            return false;

        if (!active.strictSequencing)
            return card.category == foundationCategory;

        CardData top = foundation[foundation.Count - 1];
        return card.category == top.category && card.rank == top.rank + 1;
    }

    public static bool CanMoveToTableau(CardData card, List<CardData> targetTableau, List<CardData> deckPool, int capacity = 0, int cardsToPlace = 1)
    {
        if (card == null) return false;

        bool nebulaActive = AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive;

        if (!nebulaActive && capacity > 0 && targetTableau.Count + Mathf.Max(1, cardsToPlace) > capacity)
            return false;

        if (nebulaActive)
            return true;

        if (targetTableau == null || targetTableau.Count == 0)
        {
            if (!active.restrictEmptyTableau)
                return true;

            // TOPIC always; or the category's highest rank ("capstone") when sizes are known.
            if (card.rank == 1) return true;
            if (active.categorySizes != null
                && active.categorySizes.TryGetValue(card.category, out int size)
                && card.rank == size)
                return true;
            return false;
        }

        CardData top = targetTableau[targetTableau.Count - 1];
        if (card.category != top.category)
            return false;

        if (!active.descendingTableau)
            return true;

        return card.rank == top.rank - 1;
    }

    public static bool IsDifferentColorGroup(CardCategory cat1, CardCategory cat2, Dictionary<CardCategory, int> colorGroups)
    {
        if (colorGroups.ContainsKey(cat1) && colorGroups.ContainsKey(cat2))
            return colorGroups[cat1] != colorGroups[cat2];
        return false;
    }

    public static bool IsValidSequence(List<CardData> cards)
    {
        if (cards == null || cards.Count <= 1) return true;

        if (AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive)
            return true;

        for (int i = 0; i < cards.Count - 1; i++)
        {
            if (cards[i].category != cards[i + 1].category)
                return false;

            if (active.descendingTableau && cards[i].rank != cards[i + 1].rank + 1)
                return false;
        }
        return true;
    }
}
