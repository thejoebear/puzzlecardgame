using UnityEngine;

[CreateAssetMenu(fileName = "AstralSightAbility", menuName = "Solitaire/Abilities/Astral Sight")]
public class AstralSightAbility : AbilityEffect
{
    public override void Execute(SolitaireManager manager, AbilitySystem system)
    {
        bool revealedAny = false;
        int revealed = 0;
        var fanPositions = new System.Collections.Generic.List<Vector3>(8);

        if (CardRegistry.Instance != null)
        {
            foreach (var display in CardRegistry.Instance.GetAllCards())
            {
                if (display.IsMystery && display.gameObject.activeInHierarchy)
                {
                    fanPositions.Add(display.transform.position);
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

        if (!revealedAny)
        {
            system.RefundLastAbility("No mysteries left");
            FeelFeedback.Ensure()?.InvalidMove(manager.stockPile != null ? manager.stockPile.position : Vector3.zero);
            if (ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasSeenTip(AbilityTips.SightEmpty))
            {
                ProgressionManager.Instance.MarkTipSeen(AbilityTips.SightEmpty);
                system.StartCoroutine(DeferredSightEmptyTip());
            }
            return;
        }

        if (fanPositions.Count >= 2)
            SightRevealFan.Ensure()?.Play(fanPositions.ToArray());
        SightFocusWhoosh.MaybePlay(fanPositions.Count);
        SightCastWhooshDepth.MaybePlay(fanPositions.Count);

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
