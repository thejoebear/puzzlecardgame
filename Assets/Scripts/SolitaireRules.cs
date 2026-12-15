using UnityEngine;
using System.Collections.Generic;

public static class SolitaireRules
{
    public static bool CanMoveToFoundation(CardData card, List<CardData> foundation, CardCategory? foundationCategory)
    {
        if (card == null) return false;
        if (foundation == null || foundation.Count == 0) return card.rank == 1;

        // No longer sequential: just must match the category assigned to this slot
        return card.category == foundationCategory;
    }

    /// <param name="cardsToPlace">Number of cards being dropped (stack size). Used for column capacity.</param>
    public static bool CanMoveToTableau(
        CardData card,
        List<CardData> targetTableau,
        List<CardData> deckPool,
        int capacity = 0,
        int cardsToPlace = 1)
    {
        if (card == null || targetTableau == null) return false;
<<<<<<< HEAD
=======

        // Tableau capacity: re-enabled on playability PR #3 tip. Left commented here on main
        // to avoid fighting that lane; Daily/level capacity fields are otherwise ignored on main.
        // bool nebulaActive = AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive;
        // if (!nebulaActive && capacity > 0 && targetTableau.Count >= capacity) return false;
>>>>>>> 91ba1eb (Harden audio load order, coin spend guards, drag/canvas nulls, and solver lookups.)

        bool nebulaActive = AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive;

        // Column caps are a real puzzle modifier (levels + daily). Nebula still bypasses capacity.
        if (!nebulaActive && capacity > 0 && targetTableau.Count + Mathf.Max(1, cardsToPlace) > capacity)
            return false;

        if (nebulaActive)
        {
            // Bending the Rules: stack any card regardless of category
            return true;
        }

        if (targetTableau.Count == 0)
        {
            // Allow any card to start an empty tableau pile
            return true;
        }

        CardData top = targetTableau[targetTableau.Count - 1];
<<<<<<< HEAD
=======
        if (top == null) return true;
>>>>>>> 91ba1eb (Harden audio load order, coin spend guards, drag/canvas nulls, and solver lookups.)

        // RELAXED RULES:
        // 1. No rank check (stackable in any order)
        // 2. Must be the same category to keep topics grouped
        return card.category == top.category;
    }

    public static bool IsDifferentColorGroup(CardCategory cat1, CardCategory cat2, Dictionary<CardCategory, int> colorGroups)
    {
        // Simple helper for LevelManager
        if (colorGroups.ContainsKey(cat1) && colorGroups.ContainsKey(cat2))
            return colorGroups[cat1] != colorGroups[cat2];
        return false;
    }

    public static bool IsValidSequence(List<CardData> cards)
    {
        if (cards == null || cards.Count <= 1) return true;

        if (AbilitySystem.Instance != null && AbilitySystem.Instance.isNebulaActive)
        {
            // Bending the Rules: allow dragging any stack sequence regardless of categories
            return true;
        }

        for (int i = 0; i < cards.Count - 1; i++)
        {
            // A stack is movable if it is of the same category (rank no longer matters)
            if (cards[i].category != cards[i + 1].category)
            {
                return false;
            }
        }
        return true;
    }
}
