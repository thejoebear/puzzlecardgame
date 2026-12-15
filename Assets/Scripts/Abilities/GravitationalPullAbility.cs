using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "GravitationalPullAbility", menuName = "Solitaire/Abilities/Gravitational Pull")]
public class GravitationalPullAbility : AbilityEffect
{
    public override void Execute(SolitaireManager manager, AbilitySystem system)
    {
        bool movedAny = false;
        bool foundInLoop = true;

        while (foundInLoop)
        {
            foundInLoop = false;
            
            // Check Waste
            if (manager.waste != null && manager.waste.Count > 0 && manager.wastePile != null)
            {
                CardData card = manager.waste[manager.waste.Count - 1];
                Pile wastePileComp = manager.wastePile.GetComponent<Pile>();
                if (wastePileComp != null && TryMoveToAnyFoundation(card, wastePileComp, manager))
                {
                    movedAny = true;
                    foundInLoop = true;
                    continue;
                }
            }

            // Check Tableaus
            if (manager.tableauPiles == null || manager.tableaus == null) break;
            for (int i = 0; i < manager.tableauPiles.Length; i++)
            {
                if (i >= manager.tableaus.Length || manager.tableaus[i] == null || manager.tableauPiles[i] == null) continue;
                if (manager.tableaus[i].Count > 0)
                {
                    CardData card = manager.tableaus[i][manager.tableaus[i].Count - 1];
                    Pile source = manager.tableauPiles[i].GetComponent<Pile>();
                    if (source != null && TryMoveToAnyFoundation(card, source, manager))
                    {
                        movedAny = true;
                        foundInLoop = true;
                        break;
                    }
                }
            }
        }

        if (movedAny)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCelestialCleanup();
            if (CelestialVFXManager.Instance != null) CelestialVFXManager.Instance.PlayGravityEffect(manager.stockPile.position);
            PlayFeedbackToast.Ensure()?.Show("Gravitational Pull — foundations magnetized", 1.65f);
        }
        else
        {
            // Refund handled in AbilitySystem
            system.RefundLastAbility();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
        }
    }

    private bool TryMoveToAnyFoundation(CardData card, Pile source, SolitaireManager manager)
    {
        if (card == null || source == null || manager.foundationPiles == null || manager.foundations == null) return false;

        for (int f = 0; f < manager.foundationPiles.Length; f++)
        {
            if (manager.foundationPiles[f] == null || !manager.foundationPiles[f].gameObject.activeSelf) continue;
            if (f >= manager.foundations.Length) continue;
            Pile foundationPile = manager.foundationPiles[f].GetComponent<Pile>();
            if (foundationPile == null || foundationPile.isLocked) continue;

            CardCategory? cat = manager.foundationCategories != null && f < manager.foundationCategories.Length
                ? manager.foundationCategories[f]
                : null;
            if (SolitaireRules.CanMoveToFoundation(card, manager.foundations[f], cat))
            {
                List<CardData> stack = new List<CardData> { card };
                manager.solitaireHistory.PushAndExecute(new MoveCardCommand(manager, stack, source, foundationPile));
                return true;
            }
        }
        return false;
    }
}
