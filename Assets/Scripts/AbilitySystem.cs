using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;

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
    public int chargeCost = 5;
    public TextMeshProUGUI hudCoinText;

    [Header("State")]
    public bool isNebulaActive = false;
    public int nebulaMovesRemaining = 0;
    /// <summary>When true, MoveCardCommand must not burn Nebula charges or inflate move count (Gravity auto-moves).</summary>
    public bool suppressMoveAccounting;

    private AbilitySlot lastUsedSlot;

    void Awake()
    {
        Instance = this;
        manager = GetComponent<SolitaireManager>();
    }

    void Start()
    {
        UpdateHUDCoins();
    }

    public void UpdateHUDCoins()
    {
        if (hudCoinText != null && ProgressionManager.Instance != null)
        {
            hudCoinText.text = ProgressionManager.Instance.GetCoins().ToString();
        }
    }

    public void Initialize(LevelData level)
    {
        ClearNebulaPresentation();
        isNebulaActive = false;
        nebulaMovesRemaining = 0;
        suppressMoveAccounting = false;
        lastUsedSlot = null;
        UpdateUI();
        UpdateHUDCoins();
    }

    /// <summary>Stops Nebula overlay/audio/juice left running across restart/menu.</summary>
    public void ClearNebulaPresentation()
    {
        if (CelestialVFXManager.Instance != null) CelestialVFXManager.Instance.PlayNebulaEffect(false);
        if (AudioManager.Instance != null) AudioManager.Instance.TransitionToCosmic(false, 0.25f);
        if (CelestialJuiceManager.Instance != null) CelestialJuiceManager.Instance.SetNebulaJuice(false, 0.25f);
    }

    public void UseAbility(int index)
    {
        if (abilities == null || index < 0 || index >= abilities.Count) return;
        
        AbilitySlot slot = abilities[index];
        if (slot == null || slot.effect == null) return;

        // If nebula is active, we don't want to spend more coins to "use" it again if it's already running
        // Or if the user wants to overlap? Usually abilities are one-off or toggle.
        // Nebula is a state.
        if (slot.effect is NebulaAbility && isNebulaActive)
        {
            // Already active — soft nebula tick, no spend.
            Vector3 busyPos = slot.buttonJuice != null ? slot.buttonJuice.transform.position : transform.position;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayNebulaTick(2);
            CelestialVFXManager.Ensure()?.PlaySoftSpark(busyPos);
            ComboRingVfx.Ensure()?.Pulse(busyPos, 1);
            if (slot.buttonJuice != null) slot.buttonJuice.Shake();
            MobileHaptics.Light();
            return;
        }

        if (manager == null) manager = GetComponent<SolitaireManager>();
        if (manager == null) return;
        if (!manager.IsPlayInputAllowed) return;
        if (CardDraggable.IsAnyDragging) return;

        if (ProgressionManager.Instance != null && ProgressionManager.Instance.SpendCoins(chargeCost))
        {
            lastUsedSlot = slot;
            slot.effect.Execute(manager, this);

            Vector3 castPos = slot.buttonJuice != null ? slot.buttonJuice.transform.position : transform.position;
            // Differentiated whooshes — Sight (bright), Pull (deep), Nebula (cosmic).
            // Skip if Execute refunded (lastUsedSlot cleared) so failed casts stay silent.
            if (slot.effect is NebulaAbility)
            {
                if (AudioManager.Instance != null) AudioManager.Instance.TransitionToCosmic(true, 1.5f);
                FeelFeedback.Ensure()?.NebulaEngage(castPos);
            }
            else if (lastUsedSlot != null)
            {
                if (slot.effect is GravitationalPullAbility)
                    FeelFeedback.Ensure()?.AbilityCastPull(castPos);
                else if (slot.effect is AstralSightAbility)
                    FeelFeedback.Ensure()?.AbilityCastSight(castPos);
                else
                    FeelFeedback.Ensure()?.AbilityCast(castPos);
            }

            if (slot.buttonJuice != null) slot.buttonJuice.SetPulse(true);
            string abilityMsg = PrettyAbilityName(slot.effect);
            if (slot.effect is NebulaAbility && nebulaMovesRemaining > 0)
                abilityMsg = $"Nebula — {nebulaMovesRemaining} free moves · caps ignored";
            PlayFeedbackToast.Ensure()?.Show(abilityMsg, 1.75f);

            UpdateUI();
            UpdateHUDCoins();
        }
        else
        {
            // Not enough coins — ability-flavored fail SFX + toast (playability).
            if (slot.buttonJuice != null) slot.buttonJuice.Shake();
            Vector3 pos = slot.buttonJuice != null ? slot.buttonJuice.transform.position : transform.position;
            AbilityAffordFail.Play(pos, slot.effect);
            PlayFeedbackToast.Ensure()?.Show($"Need {chargeCost} coins", 1.4f);
        }
    }

    public void RefundLastAbility()
    {
        if (lastUsedSlot != null)
        {
            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.AddCoins(chargeCost);
                UpdateHUDCoins();
            }
            UpdateUI();
            lastUsedSlot = null;
        }
    }

    public void OnMoveMade()
    {
        if (isNebulaActive)
        {
            nebulaMovesRemaining--;
            if (nebulaMovesRemaining <= 0)
            {
                isNebulaActive = false;
                if (CelestialVFXManager.Instance != null) CelestialVFXManager.Instance.PlayNebulaEffect(false);
                if (AudioManager.Instance != null) AudioManager.Instance.TransitionToCosmic(false, 2.0f);
                if (CelestialJuiceManager.Instance != null) CelestialJuiceManager.Instance.SetNebulaJuice(false, 2.0f);
                Vector3 nebulaPos = manager != null && manager.stockPile != null
                    ? manager.stockPile.position
                    : transform.position;
                // Nebula expire — soft grit exhale (distinct from Sight/Pull).
                NebulaExpireWhoosh.Play(nebulaPos);
                FeelFeedback.Ensure()?.PlayHintFallback();
                if (CelestialJuiceManager.Instance != null)
                    CelestialJuiceManager.Instance.PulseBloom(1.0f, 0.4f);
            }
            UpdateUI();
        }
    }

    public void OnMoveUndone(bool wasNebulaActive, int nebulaMovesBeforeMove)
    {
        if (!wasNebulaActive) return;

        bool needsReactivate = !isNebulaActive;
        isNebulaActive = true;
        nebulaMovesRemaining = nebulaMovesBeforeMove;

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
        foreach (var slot in abilities)
        {
            if (slot.chargeText != null)
            {
                // Special case for nebula move counter display
                if (slot.effect is NebulaAbility && isNebulaActive)
                {
                    slot.chargeText.text = $"({nebulaMovesRemaining})";
                }
                else
                {
                    slot.chargeText.text = $"{chargeCost}★";
                }
            }

            if (slot.buttonJuice != null)
            {
                bool canAfford = ProgressionManager.Instance != null && ProgressionManager.Instance.GetCoins() >= chargeCost;
                slot.buttonJuice.SetPulse(canAfford && !isNebulaActive);
            }
        }
    }

    private static string PrettyAbilityName(AbilityEffect effect)
    {
        if (effect is AstralSightAbility) return "Astral Sight";
        if (effect is GravitationalPullAbility) return "Gravitational Pull";
        if (effect is NebulaAbility) return "Nebula";
        if (effect == null) return "Ability";
        return effect.GetType().Name.Replace("Ability", "");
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
