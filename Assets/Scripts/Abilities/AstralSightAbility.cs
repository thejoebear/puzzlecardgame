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
            system.RefundLastAbility();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
        }
        else
        {
            // Override generic cast toast with a concrete payoff.
            PlayFeedbackToast.Ensure()?.Show(
                revealed == 1 ? "Astral Sight — 1 mystery revealed" : $"Astral Sight — {revealed} mysteries revealed",
                1.5f);
        }
    }
}
