using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;

[System.Serializable]
public class AbilitySlot
{
    public AbilityEffect effect;
    public TextMeshProUGUI chargeText;
    public UIButtonJuice buttonJuice;
}

public class AbilitySystem : MonoBehaviour
{
    public static AbilitySystem Instance;

    private SolitaireManager manager;

    [Header("Abilities")]
    public List<AbilitySlot> abilities = new List<AbilitySlot>();
    [Tooltip("Fallback cost when an ability asset has coinCost <= 0.")]
    public int chargeCost = 5;
    public TextMeshProUGUI hudCoinText;

    [Header("State")]
    public bool isNebulaActive = false;
    public int nebulaMovesRemaining = 0;

    private AbilitySlot lastUsedSlot;
    private int lastSpentCost;
    private bool warnedNebulaLastMove;
    private bool shownFirstAbilityTip;

    void Awake()
    {
        Instance = this;
        manager = GetComponent<SolitaireManager>();
    }

    void Start()
    {
        UpdateHUDCoins();
        UpdateUI();
        TryShowFirstAbilityTip();
    }

    public void UpdateHUDCoins()
    {
        if (hudCoinText != null && ProgressionManager.Instance != null)
        {
            hudCoinText.text = ProgressionManager.Instance.GetCoins().ToString();
        }

        // Keep any satellite coin labels in sync after spends / refunds / wins.
        CoinDisplayUI coinDisplay = FindAnyObjectByType<CoinDisplayUI>();
        if (coinDisplay != null) coinDisplay.Refresh();

        UpdateUI();
    }

    public void Initialize(LevelData level)
    {
        isNebulaActive = false;
        nebulaMovesRemaining = 0;
        warnedNebulaLastMove = false;
        lastUsedSlot = null;
        lastSpentCost = 0;
        UpdateUI();
        UpdateHUDCoins();
        TryShowFirstAbilityTip();
    }

    public int GetCost(AbilityEffect effect)
    {
        if (effect == null) return chargeCost;
        return effect.GetCoinCost(chargeCost);
    }

    public void UseAbility(int index)
    {
        if (index < 0 || index >= abilities.Count) return;

        AbilitySlot slot = abilities[index];
        if (slot.effect == null) return;

        // Nebula is a timed state — refuse re-cast while active (no double-spend).
        if (slot.effect is NebulaAbility && isNebulaActive)
        {
            PlayFeedbackToast.Ensure()?.Show($"Nebula still active — {nebulaMovesRemaining} free move{(nebulaMovesRemaining == 1 ? "" : "s")} left", 1.6f);
            return;
        }

        int cost = GetCost(slot.effect);

        if (ProgressionManager.Instance != null && ProgressionManager.Instance.SpendCoins(cost))
        {
            lastUsedSlot = slot;
            lastSpentCost = cost;
            slot.effect.Execute(manager, this);

            if (slot.effect is NebulaAbility)
            {
                warnedNebulaLastMove = false;
                if (AudioManager.Instance != null) AudioManager.Instance.TransitionToCosmic(true, 1.5f);
                int moves = nebulaMovesRemaining > 0 ? nebulaMovesRemaining : 5;
                PlayFeedbackToast.Ensure()?.Show(
                    $"Nebula — free stacks for {moves} moves (no move cost)", 2.0f);
                TryMarkFirstCastTip("tip_cast_nebula");
            }
            else if (slot.buttonJuice != null)
            {
                // Brief pulse on successful spend; ability scripts own the payoff toast.
                slot.buttonJuice.SetPulse(true);
            }

            UpdateUI();
            UpdateHUDCoins();
        }
        else
        {
            if (slot.buttonJuice != null) slot.buttonJuice.Shake();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
            PlayFeedbackToast.Ensure()?.Show($"Need {cost} Astral Coins", 1.4f);
        }
    }

    public void RefundLastAbility()
    {
        if (lastUsedSlot != null)
        {
            if (ProgressionManager.Instance != null && lastSpentCost > 0)
            {
                ProgressionManager.Instance.AddCoins(lastSpentCost);
                UpdateHUDCoins();
            }
            PlayFeedbackToast.Ensure()?.Show("Nothing to do — coins refunded", 1.4f);
            UpdateUI();
            lastUsedSlot = null;
            lastSpentCost = 0;
        }
    }

    public void OnMoveMade()
    {
        if (!isNebulaActive) return;

        nebulaMovesRemaining--;

        if (nebulaMovesRemaining == 1 && !warnedNebulaLastMove)
        {
            warnedNebulaLastMove = true;
            PlayFeedbackToast.Ensure()?.Show("Nebula: last free move", 1.5f);
        }

        if (nebulaMovesRemaining <= 0)
        {
            isNebulaActive = false;
            if (CelestialVFXManager.Instance != null) CelestialVFXManager.Instance.PlayNebulaEffect(false);
            if (AudioManager.Instance != null) AudioManager.Instance.TransitionToCosmic(false, 2.0f);
            if (CelestialJuiceManager.Instance != null) CelestialJuiceManager.Instance.SetNebulaJuice(false, 2.0f);
            PlayFeedbackToast.Ensure()?.Show("Nebula fades — category rules return", 1.8f);
        }

        UpdateUI();
    }

    public void OnMoveUndone(bool wasNebulaActive, int nebulaMovesBeforeMove)
    {
        if (!wasNebulaActive) return;

        bool needsReactivate = !isNebulaActive;
        isNebulaActive = true;
        nebulaMovesRemaining = nebulaMovesBeforeMove;
        warnedNebulaLastMove = nebulaMovesRemaining <= 1;

        if (needsReactivate)
        {
            if (CelestialVFXManager.Instance != null) CelestialVFXManager.Instance.PlayNebulaEffect(true);
            if (AudioManager.Instance != null) AudioManager.Instance.TransitionToCosmic(true, 0.5f);
            if (CelestialJuiceManager.Instance != null) CelestialJuiceManager.Instance.SetNebulaJuice(true, 0.5f);
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;

        foreach (var slot in abilities)
        {
            if (slot == null || slot.effect == null) continue;

            int cost = GetCost(slot.effect);
            bool isNebulaSlot = slot.effect is NebulaAbility;
            bool nebulaRunning = isNebulaSlot && isNebulaActive;
            bool canAfford = wallet >= cost;
            bool canCast = canAfford && !nebulaRunning;

            if (slot.chargeText != null)
            {
                if (nebulaRunning)
                {
                    // Clear countdown — not a coin price, not a star.
                    slot.chargeText.text = nebulaMovesRemaining == 1
                        ? "1 left"
                        : $"{nebulaMovesRemaining} left";
                    slot.chargeText.color = new Color(0.75f, 0.55f, 1f, 1f);
                }
                else
                {
                    // Coin cost (avoid ★ — that reads as star currency).
                    slot.chargeText.text = $"{cost}";
                    slot.chargeText.color = canAfford
                        ? new Color(1f, 0.92f, 0.55f, 1f)
                        : new Color(0.65f, 0.65f, 0.7f, 0.85f);
                }
            }

            if (slot.buttonJuice != null)
            {
                // Pulse only when this slot is a useful spend — don't kill Sight/Pull pulse during Nebula.
                bool shouldPulse = canCast && (!isNebulaSlot || !isNebulaActive);
                if (isNebulaSlot && isNebulaActive)
                    shouldPulse = true; // keep Nebula button alive as an active-state beacon
                slot.buttonJuice.SetPulse(shouldPulse);
                slot.buttonJuice.SetAffordable(canCast || nebulaRunning);
            }

            Button button = slot.buttonJuice != null
                ? slot.buttonJuice.GetComponent<Button>()
                : null;
            if (button != null && !nebulaRunning)
            {
                // Keep clickable so we can shake + toast on refuse; visual dim handles affordance.
                button.interactable = true;
            }
        }

        NebulaStatusHud.Ensure()?.Refresh(isNebulaActive, nebulaMovesRemaining);
    }

    private void TryShowFirstAbilityTip()
    {
        if (shownFirstAbilityTip) return;
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.HasSeenTip("tip_abilities_economy")) return;

        shownFirstAbilityTip = true;
        StartCoroutine(DeferredAbilityTip());
    }

    private IEnumerator DeferredAbilityTip()
    {
        yield return new WaitForSecondsRealtime(1.2f);
        if (ProgressionManager.Instance == null) yield break;
        if (ProgressionManager.Instance.HasSeenTip("tip_abilities_economy")) yield break;

        ProgressionManager.Instance.MarkTipSeen("tip_abilities_economy");
        PlayFeedbackToast.Ensure()?.Show(
            "Astral Coins fuel abilities — Sight is cheap, Nebula is premium", 3.4f);
    }

    private void TryMarkFirstCastTip(string tipId)
    {
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
        ProgressionManager.Instance.MarkTipSeen(tipId);
    }

    // Legacy methods for UI button compatibility if needed, but better to call UseAbility(index)
    [System.Obsolete("Use UseAstralSight instead")]
    public void UseFocus() => UseAstralSight();
    public void UseAstralSight() => UseAbility(0);
    [System.Obsolete("Use UseGravitationalPull instead")]
    public void UseCelestialPull() => UseGravitationalPull();
    public void UseGravitationalPull() => UseAbility(1);
    public void UseNebula() => UseAbility(2);
}
