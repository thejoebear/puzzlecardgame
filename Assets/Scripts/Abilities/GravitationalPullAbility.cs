using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "GravitationalPullAbility", menuName = "Solitaire/Abilities/Gravitational Pull")]
public class GravitationalPullAbility : AbilityEffect
{
    public override void Execute(SolitaireManager manager, AbilitySystem system)
    {
        bool movedAny = false;
        bool foundInLoop = true;
        int cascadeIndex = 0;

        while (foundInLoop)
        {
            foundInLoop = false;
            
            // Check Waste
            if (manager.waste.Count > 0)
            {
                CardData card = manager.waste[manager.waste.Count - 1];
                if (TryMoveToAnyFoundation(card, manager.wastePile.GetComponent<Pile>(), manager, ref cascadeIndex))
                {
                    movedAny = true;
                    foundInLoop = true;
                    continue;
                }
            }

            // Check Tableaus
            for (int i = 0; i < manager.tableauPiles.Length; i++)
            {
                if (manager.tableaus[i].Count > 0)
                {
                    CardData card = manager.tableaus[i][manager.tableaus[i].Count - 1];
                    if (TryMoveToAnyFoundation(card, manager.tableauPiles[i].GetComponent<Pile>(), manager, ref cascadeIndex))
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
            // Cast whoosh owned by AbilitySystem.AbilityCastPull — avoid double-fire.
            Vector3 finalePos = manager.stockPile != null ? manager.stockPile.position : Vector3.zero;
            if (CelestialVFXManager.Instance != null) CelestialVFXManager.Instance.PlayGravityEffect(finalePos);
            PullCascadeFinale.MaybePlay(cascadeIndex, finalePos);
            AbilityPullShake.MaybePlay(cascadeIndex);
        }
        else
        {
            // Refund handled in AbilitySystem
            system.RefundLastAbility();
            FeelFeedback.Ensure()?.InvalidMove(manager.stockPile != null ? manager.stockPile.position : Vector3.zero);
        }
    }

    private bool TryMoveToAnyFoundation(CardData card, Pile source, SolitaireManager manager, ref int cascadeIndex)
    {
        for (int f = 0; f < manager.foundationPiles.Length; f++)
        {
            if (manager.foundationPiles[f].gameObject.activeSelf && !manager.foundationPiles[f].GetComponent<Pile>().isLocked)
            {
                if (SolitaireRules.CanMoveToFoundation(card, manager.foundations[f], manager.foundationCategories[f]))
                {
                    List<CardData> stack = new List<CardData> { card };
                    Vector3 from = source.transform.position;
                    Vector3 to = manager.foundationPiles[f].position;
                    FeelFeedback.Ensure()?.AutoMoveTrail(from, to, true);
                    PullTrailDensity.Play(from, to, cascadeIndex);
                    if (cascadeIndex >= 1)
                        CascadeStaggerSpark.Ensure()?.Play(from, to, Mathf.Min(cascadeIndex + 2, 5));
                    manager.solitaireHistory.PushAndExecute(new MoveCardCommand(manager, stack, source, manager.foundationPiles[f].GetComponent<Pile>()));
                    cascadeIndex++;
                    return true;
                }
            }
        }
        return false;
    }
}
