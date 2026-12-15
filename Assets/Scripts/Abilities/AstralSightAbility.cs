using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "AstralSightAbility", menuName = "Solitaire/Abilities/Astral Sight")]
public class AstralSightAbility : AbilityEffect
{
    public override void Execute(SolitaireManager manager, AbilitySystem system)
    {
        bool revealedAny = false;
        int revealIndex = 0;
        var fanPositions = new System.Collections.Generic.List<Vector3>(8);

        if (CardRegistry.Instance != null)
        {
            foreach (var display in CardRegistry.Instance.GetAllCards())
            {
                if (display.IsMystery && display.gameObject.activeInHierarchy)
                {
                    display.RevealMystery();
                    revealedAny = true;
                    fanPositions.Add(display.transform.position);
                    display.GetComponent<CardMotion>()?.RevealPop();
                    if (CelestialVFXManager.Instance != null)
                    {
                        CelestialVFXManager.Instance.PlayFocusEffect(display.transform.position);
                    }
                    // AbilityCastSight owns the cast SFX — visual focus only per reveal.
                    revealIndex++;
                }
            }
        }

        if (fanPositions.Count >= 2)
            SightRevealFan.Ensure()?.Play(fanPositions.ToArray());
        SightFocusWhoosh.MaybePlay(fanPositions.Count);
        SightCastWhooshDepth.MaybePlay(fanPositions.Count);

        if (!revealedAny)
        if (revealedAny)
        {
            PlayFeedbackToast.Ensure()?.Show("Astral Sight — mysteries revealed", 1.55f);
        }
        else
        {
            system.RefundLastAbility();
            FeelFeedback.Ensure()?.InvalidMove(manager.stockPile != null ? manager.stockPile.position : Vector3.zero);
        }
        // Cast whoosh owned by AbilitySystem.AbilityCastSight — avoid double-fire.
    }
}
