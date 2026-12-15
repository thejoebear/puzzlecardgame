using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

/// <summary>
/// Hold an ability button to read its name, cost, and what it does.
/// </summary>
public class AbilityHoldTip : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public AbilityEffect effect;
    public AbilitySystem system;

    private Coroutine holdRoutine;

    public static void EnsureOn(AbilitySlot slot, AbilitySystem system)
    {
        if (slot == null || slot.buttonJuice == null || slot.effect == null || system == null) return;
        AbilityHoldTip tip = slot.buttonJuice.GetComponent<AbilityHoldTip>();
        if (tip == null) tip = slot.buttonJuice.gameObject.AddComponent<AbilityHoldTip>();
        tip.effect = slot.effect;
        tip.system = system;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (holdRoutine != null) StopCoroutine(holdRoutine);
        holdRoutine = StartCoroutine(HoldRoutine());
    }

    public void OnPointerUp(PointerEventData eventData) => CancelHold();
    public void OnPointerExit(PointerEventData eventData) => CancelHold();

    private void CancelHold()
    {
        if (holdRoutine != null)
        {
            StopCoroutine(holdRoutine);
            holdRoutine = null;
        }
    }

    private IEnumerator HoldRoutine()
    {
        yield return new WaitForSecondsRealtime(0.45f);
        if (effect == null) yield break;

        int cost = system != null ? system.GetCost(effect) : effect.GetCoinCost();
        int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
        string name = AbilityEconomy.ShortName(effect);
        string body = !string.IsNullOrEmpty(effect.description)
            ? effect.description
            : effect.GetCastMessage();

        if (body != null)
            body = body.Replace('\n', ' ').Replace('\r', ' ').Trim();

        // Keep it short for the toast strip.
        if (body != null && body.Length > 90)
            body = body.Substring(0, 87) + "…";

        if (effect is NebulaAbility && system != null && system.isNebulaActive)
        {
            string active = $"Nebula active — {system.nebulaMovesRemaining} free move{(system.nebulaMovesRemaining == 1 ? "" : "s")} left";
            if (system.Board != null)
            {
                int stake = system.Board.GetCurrentWinStake(out int stars);
                if (stars >= 2 && stake > 0)
                    active += $" · protects {stake}c";
            }
            PlayFeedbackToast.Ensure()?.Show(active, 2.4f);
        }
        else
        {
            string glyph = AbilityEconomy.CostGlyph(cost, wallet);
            int shortfall = AbilityEconomy.Shortfall(wallet, cost);
            string afford;
            if (wallet >= cost)
            {
                afford = "ready";
                if (effect is AstralSightAbility && system != null && system.HasMysteriesOnBoard())
                    afford = "ready · mysteries";
                else if (effect is GravitationalPullAbility && system != null && system.HasLegalPullTargets())
                    afford = "ready · legal tops";
                else if (effect is NebulaAbility)
                    afford = "ready · dig window";
            }
            else if (AbilityEconomy.IsNearMiss(wallet, cost))
                afford = $"{shortfall} short · clear a category";
            else if (wallet > 0)
                afford = $"{shortfall} short";
            else
                afford = "need coins";
            PlayFeedbackToast.Ensure()?.Show($"{name} {glyph} · {wallet}/{cost} ({afford}) — {body}", 3.2f);
        }
        // Swallow the click that fires when the finger lifts after a long-press.
        if (system != null)
        {
            system.suppressNextCast = true;
            system.StartCoroutine(ClearSuppressSoon(system));
        }
        holdRoutine = null;
    }

    private static System.Collections.IEnumerator ClearSuppressSoon(AbilitySystem system)
    {
        // If OnClick never fires (rare), don't leave casts blocked.
        yield return new WaitForSecondsRealtime(0.35f);
        if (system != null) system.suppressNextCast = false;
    }
}
