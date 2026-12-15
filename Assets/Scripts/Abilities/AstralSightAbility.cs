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
                    if (CelestialVFXManager.Instance != null)
                    {
                        CelestialVFXManager.Instance.PlayFocusEffect(display.transform.position);
                    }
                }
            }
        }

        if (!revealedAny)
        {
            system.RefundLastAbility("No mysteries left — coins refunded");
            if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
        }
        else
        {
            bool first = ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasSeenTip("tip_cast_sight");
            if (first && ProgressionManager.Instance != null)
                ProgressionManager.Instance.MarkTipSeen("tip_cast_sight");

            // First cast teaches the verb; later casts report the count.
            string msg = first
                ? "Astral Sight — mysteries stay revealed for this deal"
                : (revealed == 1
                    ? "Astral Sight — 1 mystery revealed"
                    : $"Astral Sight — {revealed} mysteries revealed");
            PlayFeedbackToast.Ensure()?.Show(msg, first ? 2.2f : 1.5f);
        }
    }
}
