using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "AstralSightAbility", menuName = "Solitaire/Abilities/Astral Sight")]
public class AstralSightAbility : AbilityEffect
{
    public override void Execute(SolitaireManager manager, AbilitySystem system)
    {
        bool revealedAny = false;
        int revealed = 0;

        if (CardRegistry.Instance != null)
        {
            foreach (var display in CardRegistry.Instance.GetAllCards())
            {
                if (display.IsMystery && display.gameObject.activeInHierarchy)
                {
                    display.RevealMystery();
                    revealedAny = true;
                    revealed++;
                    display.GetComponent<CardMotion>()?.RevealPop();
                    if (CelestialVFXManager.Instance != null)
                    {
                        CelestialVFXManager.Instance.PlayFocusEffect(display.transform.position);
                    }
                }
            }
        }

        if (revealedAny)
        {
            PlayFeedbackToast.Ensure()?.Show("Astral Sight — mysteries revealed", 1.55f);
        }
        else
        {
            system.RefundLastAbility("No mysteries left");
            if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
            if (ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasSeenTip(AbilityTips.SightEmpty))
            {
                ProgressionManager.Instance.MarkTipSeen(AbilityTips.SightEmpty);
                system.StartCoroutine(DeferredSightEmptyTip());
            }
        }
        else
        {
            bool first = ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasSeenTip(AbilityTips.CastSight);
            if (first && ProgressionManager.Instance != null)
                ProgressionManager.Instance.MarkTipSeen(AbilityTips.CastSight);

            // First cast teaches the verb; later casts report the count.
            int cost = system != null ? system.GetCost(this) : GetCoinCost();
            int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
            string walletCue = AbilityEconomy.WalletCue(wallet);
            string spend = AbilityEconomy.SpendCue(cost);
            string msg = first
                ? $"Astral Sight {spend} — mysteries stay revealed for this deal · {walletCue}"
                : (revealed == 1
                    ? $"Sight {spend} — 1 mystery revealed · {walletCue}"
                    : $"Sight {spend} — {revealed} mysteries revealed · {walletCue}");
            PlayFeedbackToast.Ensure()?.Show(msg, first ? 2.2f : 1.5f);

            // Soft follow-up: board is open — Pull can clean legal tops.
            if (ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasSeenTip(AbilityTips.SightThenPull)
                && ProgressionManager.Instance.GetCoins() >= AbilityEconomy.PullCostDefault
                && system != null)
            {
                ProgressionManager.Instance.MarkTipSeen(AbilityTips.SightThenPull);
                system.StartCoroutine(DeferredSightPullTip());
            }
        }
    }

    private static System.Collections.IEnumerator DeferredSightPullTip()
    {
        yield return new WaitForSecondsRealtime(1.6f);
        PlayFeedbackToast.Ensure()?.Show(
            $"Board open — Pull ({AbilityEconomy.PullCostDefault}) can tidy legal tops", 2.2f);
    }

    private static System.Collections.IEnumerator DeferredSightEmptyTip()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        PlayFeedbackToast.Ensure()?.Show(
            "Sight waits for mysteries — refunds never waste the cast", 2.2f);
    }
}
