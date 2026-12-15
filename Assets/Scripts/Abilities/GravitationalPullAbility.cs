using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "GravitationalPullAbility", menuName = "Solitaire/Abilities/Gravitational Pull")]
public class GravitationalPullAbility : AbilityEffect
{
    public override void Execute(SolitaireManager manager, AbilitySystem system)
    {
        bool movedAny = false;
        bool foundInLoop = true;
        int pulled = 0;
        int cascadeIndex = 0;

        // Pull auto-sorts should not eat Nebula's free-stack budget.
        bool prevSuppress = system.suppressNebulaConsume;
        system.suppressNebulaConsume = true;
        try
        {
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
                        pulled++;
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
                            pulled++;
                            break;
                        }
                    }
                }
            }
        }
        finally
        {
            system.suppressNebulaConsume = prevSuppress;
        }

        if (movedAny)
        {
            // Cast whoosh owned by AbilitySystem.AbilityCastPull — avoid double-fire.
            Vector3 finalePos = manager.stockPile != null ? manager.stockPile.position : Vector3.zero;
            if (CelestialVFXManager.Instance != null) CelestialVFXManager.Instance.PlayGravityEffect(finalePos);
            PullCascadeFinale.MaybePlay(cascadeIndex, finalePos);
            AbilityPullShake.MaybePlay(cascadeIndex);
            bool first = ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasSeenTip(AbilityTips.CastPull);
            if (first && ProgressionManager.Instance != null)
                ProgressionManager.Instance.MarkTipSeen(AbilityTips.CastPull);

            bool duringNebula = system != null && system.isNebulaActive;
            int cost = system != null ? system.GetCost(this) : GetCoinCost();
            int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
            string walletCue = AbilityEconomy.WalletCue(wallet);
            string spend = AbilityEconomy.SpendCue(cost);
            string msg;
            if (first)
                msg = $"Gravitational Pull {spend} — auto-sorts every legal top card · {walletCue}";
            else if (duringNebula)
                msg = pulled == 1
                    ? $"Pull + Nebula {spend} — 1 sorted (window kept) · {walletCue}"
                    : $"Pull + Nebula {spend} — {pulled} sorted (window kept) · {walletCue}";
            else if (pulled >= 3)
                msg = $"Pull {spend} — {pulled} cards swept · {walletCue}";
            else
                msg = pulled == 1
                    ? $"Pull {spend} — 1 card sorted · {walletCue}"
                    : $"Pull {spend} — {pulled} cards sorted · {walletCue}";
            PlayFeedbackToast.Ensure()?.Show(msg, first || duringNebula || pulled >= 3 ? 2.2f : 1.5f);
        }
        else
        {
            system.RefundLastAbility("No legal tops");
            FeelFeedback.Ensure()?.InvalidMove(manager.stockPile != null ? manager.stockPile.position : Vector3.zero);
            if (ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasSeenTip(AbilityTips.PullEmpty))
            {
                ProgressionManager.Instance.MarkTipSeen(AbilityTips.PullEmpty);
                system.StartCoroutine(DeferredPullEmptyTip());
            }
        }
    }

    private static System.Collections.IEnumerator DeferredPullEmptyTip()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        PlayFeedbackToast.Ensure()?.Show(
            "Pull needs a legal foundation top — refunds keep the spend safe", 2.2f);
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
