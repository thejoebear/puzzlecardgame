using UnityEngine;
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

    private AbilitySlot lastUsedSlot;
    private bool lastSpendWasFree;
    private int[] freeChargesRemaining = new int[3];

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
            hudCoinText.text = ProgressionManager.Instance.GetCoins().ToString();
    }

    public void Initialize(LevelData level)
    {
        Initialize(level, null, null, null);
    }

    public void Initialize(LevelData level, int? astralSightOverride, int? gravitationalPullOverride, int? nebulaOverride)
    {
        isNebulaActive = false;
        nebulaMovesRemaining = 0;
        lastSpendWasFree = false;

        int asCharges = astralSightOverride ?? (level != null ? level.astralSightCharges : 2);
        int gpCharges = gravitationalPullOverride ?? (level != null ? level.gravitationalPullCharges : 1);
        int nebCharges = nebulaOverride ?? (level != null ? level.nebulaCharges : 1);

        if (ProgressionManager.Instance != null)
        {
            asCharges += ProgressionManager.Instance.GetShopBonusCharges(0);
            gpCharges += ProgressionManager.Instance.GetShopBonusCharges(1);
            nebCharges += ProgressionManager.Instance.GetShopBonusCharges(2);
        }

        freeChargesRemaining = new[] { asCharges, gpCharges, nebCharges };
        UpdateUI();
        UpdateHUDCoins();
    }

    public void UseAbility(int index)
    {
        if (index < 0 || index >= abilities.Count) return;

        AbilitySlot slot = abilities[index];
        if (slot.effect == null) return;
        if (slot.effect is NebulaAbility && isNebulaActive) return;

        bool usedFree = false;
        if (index < freeChargesRemaining.Length && freeChargesRemaining[index] > 0)
        {
            freeChargesRemaining[index]--;
            usedFree = true;
        }
        else if (ProgressionManager.Instance == null || !ProgressionManager.Instance.SpendCoins(chargeCost))
        {
            if (slot.buttonJuice != null) slot.buttonJuice.Shake();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
            return;
        }

        lastUsedSlot = slot;
        lastSpendWasFree = usedFree;
        slot.effect.Execute(manager, this);

        if (slot.effect is NebulaAbility)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.TransitionToCosmic(true, 1.5f);
        }

        UpdateUI();
        UpdateHUDCoins();
    }

    public void RefundLastAbility()
    {
        if (lastUsedSlot == null) return;

        int index = abilities.IndexOf(lastUsedSlot);
        if (lastSpendWasFree)
        {
            if (index >= 0 && index < freeChargesRemaining.Length)
                freeChargesRemaining[index]++;
        }
        else if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.AddCoins(chargeCost);
            UpdateHUDCoins();
        }

        UpdateUI();
        lastUsedSlot = null;
    }

    public void OnMoveMade()
    {
        if (!isNebulaActive) return;

        nebulaMovesRemaining--;
        if (nebulaMovesRemaining <= 0)
        {
            isNebulaActive = false;
            if (CelestialVFXManager.Instance != null) CelestialVFXManager.Instance.PlayNebulaEffect(false);
            if (AudioManager.Instance != null) AudioManager.Instance.TransitionToCosmic(false, 2.0f);
            if (CelestialJuiceManager.Instance != null) CelestialJuiceManager.Instance.SetNebulaJuice(false, 2.0f);
        }
        UpdateUI();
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
        for (int i = 0; i < abilities.Count; i++)
        {
            var slot = abilities[i];
            if (slot.chargeText != null)
            {
                if (slot.effect is NebulaAbility && isNebulaActive)
                {
                    slot.chargeText.text = $"({nebulaMovesRemaining})";
                }
                else if (i < freeChargesRemaining.Length && freeChargesRemaining[i] > 0)
                {
                    slot.chargeText.text = $"Free {freeChargesRemaining[i]}";
                }
                else
                {
                    slot.chargeText.text = $"{chargeCost}★";
                }
            }

            if (slot.buttonJuice != null)
            {
                bool hasFree = i < freeChargesRemaining.Length && freeChargesRemaining[i] > 0;
                bool canAfford = hasFree ||
                    (ProgressionManager.Instance != null && ProgressionManager.Instance.GetCoins() >= chargeCost);
                slot.buttonJuice.SetPulse(canAfford && !isNebulaActive);
            }
        }
    }

    [System.Obsolete("Use UseAstralSight instead")]
    public void UseFocus() => UseAstralSight();
    public void UseAstralSight() => UseAbility(0);
    [System.Obsolete("Use UseGravitationalPull instead")]
    public void UseCelestialPull() => UseGravitationalPull();
    public void UseGravitationalPull() => UseAbility(1);
    public void UseNebula() => UseAbility(2);
}
