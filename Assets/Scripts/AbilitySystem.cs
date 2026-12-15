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
    /// <summary>Board this ability bar is wired to (for stake / tip copy).</summary>
    public SolitaireManager Board => manager;

    [Header("Abilities")]
    public List<AbilitySlot> abilities = new List<AbilitySlot>();
    [Tooltip("Fallback cost when an ability asset has coinCost <= 0.")]
    public int chargeCost = 5;
    public TextMeshProUGUI hudCoinText;

    [Header("State")]
    public bool isNebulaActive = false;
    public int nebulaMovesRemaining = 0;
    /// <summary>Full free-stack window length for this Nebula cast (status strip accent).</summary>
    public int nebulaWindowSize = AbilityEconomy.NebulaMovesDefault;

    /// <summary>
    /// When true, card moves (e.g. Gravitational Pull auto-sorts) do not burn the Nebula window.
    /// </summary>
    public bool suppressNebulaConsume;

    /// <summary>Set by hold-to-read tips so releasing after a long-press doesn't cast.</summary>
    public bool suppressNextCast;

    private AbilitySlot lastUsedSlot;
    private bool voidModeActive;
    private LevelData boundLevel;
    private int lastSpentCost;
    private bool warnedNebulaLastMove;
    private bool shownFirstAbilityTip;
    private bool shownNebulaAffordableTip;
    private bool shownSightAffordableTip;
    private bool shownPullAffordableTip;
    private bool shownBrokeTipThisDeal;
    private bool shownFirstNebulaBurnTip;
    private int coinsSpentThisDeal;
    private int lastDisplayedCoins = -1;
    private Coroutine coinPopRoutine;
    private Coroutine costFlashRoutine;
    private TextMeshProUGUI spendFlashLabel;
    private CoinDisplayUI cachedCoinDisplay;

    void Awake()
    {
        Instance = this;
        manager = GetComponent<SolitaireManager>();
    }

    void Start()
    {
        WireHoldTips();
        UpdateHUDCoins();
        UpdateUI();
        TryShowFirstAbilityTip();
    }

    private void WireHoldTips()
    {
        foreach (var slot in abilities)
            AbilityHoldTip.EnsureOn(slot, this);
    }

    public void UpdateHUDCoins()
    {
        int coins = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
        int previousCoins = lastDisplayedCoins;
        bool changed = previousCoins >= 0 && coins != previousCoins;
        bool gained = changed && coins > previousCoins;

        if (hudCoinText != null)
        {
            hudCoinText.text = coins.ToString();
            if (changed) PopCoinHud(gained);
        }

        // Keep any satellite coin labels in sync after spends / refunds / wins.
        if (cachedCoinDisplay == null)
            cachedCoinDisplay = FindAnyObjectByType<CoinDisplayUI>();
        if (cachedCoinDisplay != null) cachedCoinDisplay.Refresh(animate: changed, gained: gained);

        UpdateUI();
        TryShowSightAffordableTip(previousCoins, coins);
        TryShowPullAffordableTip(previousCoins, coins);
        TryShowNebulaAffordableTip(previousCoins, coins);
        TryShowBrokeTip(previousCoins, coins);
        TryShowNearMissTip(previousCoins, coins);
        lastDisplayedCoins = coins;
    }

    /// <summary>Call after board changes so ability pulses track usefulness.</summary>
    public void RefreshAffordance()
    {
        UpdateUI();
    }

    public void Initialize(LevelData level)
    {
        isNebulaActive = false;
        nebulaMovesRemaining = 0;
        nebulaWindowSize = AbilityEconomy.NebulaMovesDefault;
        suppressNebulaConsume = false;
        warnedNebulaLastMove = false;
        shownBrokeTipThisDeal = false;
        shownFirstNebulaBurnTip = false;
        coinsSpentThisDeal = 0;
        lastUsedSlot = null;
        lastSpentCost = 0;
        // Void has no foundations — Gravitational Pull would always no-op / refund.
        boundLevel = level;
        voidModeActive = level != null && (level.isTheVoid || level.foundationSlots == 0);
        if (costFlashRoutine != null)
        {
            StopCoroutine(costFlashRoutine);
            costFlashRoutine = null;
        }
        spendFlashLabel = null;
        WireHoldTips();
        UpdateUI();
        UpdateHUDCoins();
        TryShowFirstAbilityTip();
        TryShowMysteriesSightTip();
        TryShowStakeHudTip();
    }

    public int GetCost(AbilityEffect effect)
    {
        int fallback = chargeCost > 0 ? chargeCost : AbilityEconomy.PullCostDefault;
        if (effect == null) return fallback;
        int cost = effect.GetCoinCost(fallback);
        return cost > 0 ? cost : fallback;
    }

    public void UseAbility(int index)
    {
        if (suppressNextCast)
        {
            suppressNextCast = false;
            return;
        }

        if (index < 0 || index >= abilities.Count) return;

        AbilitySlot slot = abilities[index];
        if (slot.effect == null) return;

        if (manager == null) manager = GetComponent<SolitaireManager>();
        if (manager == null) return;
        if (!manager.IsPlayInputAllowed) return;
        if (CardDraggable.IsAnyDragging) return;

        // Nebula is a timed state — refuse re-cast while active (no double-spend).
        if (slot.effect is NebulaAbility && isNebulaActive)
        {
            string activeMsg =
                $"Nebula still active — {nebulaMovesRemaining} free move{(nebulaMovesRemaining == 1 ? "" : "s")} left";
            if (manager != null)
            {
                int stakeNow = manager.GetCurrentWinStake(out int starsNow);
                if (starsNow >= 2 && stakeNow > 0)
                    activeMsg += $" · protects {stakeNow}c";
            }
            PlayFeedbackToast.Ensure()?.Show(activeMsg, 1.6f, urgent: true);
            int walletNow = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
            if (walletNow >= AbilityEconomy.PullCostDefault && BoardHasLegalPull())
                StartCoroutine(DeferredToast(
                    $"Pull ({AbilityEconomy.PullCostDefault}) still works under Nebula · {AbilityEconomy.WalletCue(walletNow)}", 2.0f, 1.5f));
            return;
        }

        int cost = GetCost(slot.effect);
        int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;

        if (voidModeActive && slot.effect is GravitationalPullAbility)
        {
            string flavor = boundLevel != null
                ? DailyChallengeManager.DisplayNameForArchetypeId(boundLevel.dailyArchetypeId)
                : null;
            string msg = string.IsNullOrEmpty(flavor) || flavor.IndexOf("Void", System.StringComparison.OrdinalIgnoreCase) < 0
                ? "The Void has no foundations — Pull is sealed."
                : $"{flavor}: no foundations — Pull is sealed.";
            PlayFeedbackToast.Ensure()?.Show(msg, 2.6f, urgent: true);
            if (slot.buttonJuice != null) slot.buttonJuice.Shake();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
            MobileHaptics.Light();
            return;
        }

        if (ProgressionManager.Instance != null && ProgressionManager.Instance.SpendCoins(cost))
        {
            lastUsedSlot = slot;
            lastSpentCost = cost;
            coinsSpentThisDeal += cost;
            if (slot.chargeText != null)
            {
                if (costFlashRoutine != null)
                {
                    StopCoroutine(costFlashRoutine);
                    costFlashRoutine = null;
                    spendFlashLabel = null;
                }
                costFlashRoutine = StartCoroutine(FlashSpendCost(slot.chargeText, cost));
            }
            slot.effect.Execute(manager, this);

            // Lose panel copy invites ability spend — resume play so the board is interactable again
            if (manager != null)
                manager.ResumeFromLoseIfNeeded();

            Vector3 castPos = slot.buttonJuice != null ? slot.buttonJuice.transform.position : transform.position;
            // Differentiated whooshes — Sight (bright), Pull (deep), Nebula (cosmic).
            // Skip if Execute refunded (lastUsedSlot cleared) so failed casts stay silent.
            if (slot.effect is NebulaAbility && lastUsedSlot != null)
            {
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

            if (slot.effect is NebulaAbility)
            {
                warnedNebulaLastMove = false;
                if (AudioManager.Instance != null) AudioManager.Instance.TransitionToCosmic(true, 1.5f);
                int moves = nebulaMovesRemaining > 0 ? nebulaMovesRemaining : AbilityEconomy.NebulaMovesDefault;
                nebulaWindowSize = moves;
                int walletAfter = ProgressionManager.Instance != null
                    ? ProgressionManager.Instance.GetCoins()
                    : 0;
                string nebulaMsg =
                    $"Nebula {AbilityEconomy.SpendCue(cost)} — free stacks for {moves} moves · {AbilityEconomy.WalletCue(walletAfter)}";
                if (manager != null)
                {
                    int stakeNow = manager.GetCurrentWinStake(out int starsNow);
                    if (starsNow >= 2 && stakeNow > 0)
                        nebulaMsg += $" · protects {stakeNow}c @{starsNow}★";
                    else
                        nebulaMsg += " · free stacks pause the move counter";
                }
                PlayFeedbackToast.Ensure()?.Show(nebulaMsg, 2.2f);
                TryMarkFirstCastTip(AbilityTips.CastNebula);
                StartCoroutine(FlashNebulaBoardHint());
                if (ProgressionManager.Instance != null
                    && !ProgressionManager.Instance.HasSeenTip(AbilityTips.NebulaStockCost))
                {
                    ProgressionManager.Instance.MarkTipSeen(AbilityTips.NebulaStockCost);
                    // Covers the on-draw stock tip so the cast beat isn't double-taught.
                    ProgressionManager.Instance.MarkTipSeen(AbilityTips.NebulaStockSafe);
                    StartCoroutine(DeferredToast(
                        "Free stacks pause stars — stock draws still cost a move", 2.4f, 2.0f));
                }
                else if (manager != null
                    && ProgressionManager.Instance != null
                    && !ProgressionManager.Instance.HasSeenTip(AbilityTips.NebulaBoughtTime))
                {
                    int untilDrop = manager.MovesUntilStarDrop();
                    if (untilDrop >= 0 && untilDrop <= 2)
                    {
                        ProgressionManager.Instance.MarkTipSeen(AbilityTips.NebulaBoughtTime);
                        StartCoroutine(DeferredToast(
                            "Nebula bought time — free stacks won't tick the stake", 2.2f, 2.0f));
                    }
                }
            }
            else if (slot.buttonJuice != null)
            {
                // Brief pulse on successful spend; ability scripts own the payoff toast.
                slot.buttonJuice.SetPulse(true);
            }

            if (slot.buttonJuice != null) slot.buttonJuice.SetPulse(true);
            string abilityMsg = PrettyAbilityName(slot.effect);
            if (slot.effect is NebulaAbility && nebulaMovesRemaining > 0)
                abilityMsg = $"Nebula — {nebulaMovesRemaining} free moves · caps ignored";
            PlayFeedbackToast.Ensure()?.Show(abilityMsg, 1.75f);

            UpdateUI();
            UpdateHUDCoins();
            TryShowSpentBudgetTip();
            FirstSessionHook.Instance?.NotifyAbilityUsed(slot.effect != null ? slot.effect.GetType().Name : "ability");
        }
        else
        {
            if (slot.buttonJuice != null) slot.buttonJuice.Shake();
            Vector3 refusePos = slot.buttonJuice != null ? slot.buttonJuice.transform.position : transform.position;
            AbilityAffordFail.Play(refusePos, slot.effect);

            int shortfall = AbilityEconomy.Shortfall(wallet, cost);
            string abilityName = AbilityEconomy.ShortName(slot.effect);
            string glyph = AbilityEconomy.CostGlyph(cost, wallet);
            string cheaper = FindCheaperAffordableTip(wallet, cost);
            if (wallet > 0)
            {
                string msg = $"{abilityName} {glyph}: need {cost} — have {wallet} ({shortfall} short)";
                string waiting = RefuseBoardCue(slot.effect);
                if (!string.IsNullOrEmpty(waiting))
                    msg += $" · {waiting}";
                if (AbilityEconomy.IsNearMiss(wallet, cost))
                    msg += " · clear a category";
                else if (!string.IsNullOrEmpty(cheaper))
                    msg += $" · {cheaper}";
                else if (manager != null)
                {
                    int stake = manager.GetCurrentWinStake(out _);
                    if (stake > 0)
                        msg += $" · win stake {stake}c";
                }
                PlayFeedbackToast.Ensure()?.Show(msg, 1.8f, urgent: true);
            }
            else
            {
                string msg = $"{abilityName} {glyph}: need {cost} Astral Coins";
                if (!string.IsNullOrEmpty(cheaper))
                    msg += $" · {cheaper}";
                else if (manager != null)
                {
                    int stake = manager.GetCurrentWinStake(out _);
                    if (stake > 0)
                        msg += $" · win stake {stake}c";
                }
                PlayFeedbackToast.Ensure()?.Show(msg, 1.5f, urgent: true);
            }

            TryShowFirstRefuseTip(shortfall);
        }
    }

    public void RefundLastAbility(string reason = null)
    {
        if (lastUsedSlot != null)
        {
            int refund = lastSpentCost;
            if (ProgressionManager.Instance != null && refund > 0)
            {
                ProgressionManager.Instance.AddCoins(refund);
                coinsSpentThisDeal = Mathf.Max(0, coinsSpentThisDeal - refund);
                if (lastUsedSlot.chargeText != null)
                {
                    if (costFlashRoutine != null)
                    {
                        StopCoroutine(costFlashRoutine);
                        costFlashRoutine = null;
                        spendFlashLabel = null;
                    }
                    costFlashRoutine = StartCoroutine(FlashRefundCost(lastUsedSlot.chargeText, refund));
                }
                UpdateHUDCoins();
            }
            string abilityName = AbilityEconomy.ShortName(lastUsedSlot.effect);
            int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
            string walletCue = AbilityEconomy.WalletCue(wallet);
            string msg;
            if (string.IsNullOrEmpty(reason))
                msg = refund > 0
                    ? $"{abilityName}: nothing to do · {AbilityEconomy.RefundCue(refund)} · {walletCue}"
                    : $"{abilityName}: nothing to do";
            else if (refund > 0 && reason.IndexOf("refund", System.StringComparison.OrdinalIgnoreCase) < 0)
                msg = $"{abilityName}: {reason} · {AbilityEconomy.RefundCue(refund)} · {walletCue}";
            else
                msg = $"{abilityName}: {reason}";
            // Refunds jump the queue so failed casts feel instant.
            PlayFeedbackToast.Ensure()?.Show(msg, 1.6f, urgent: true);
            TryShowFirstRefundTip();
            UpdateUI();

            // Soft: refund may exactly re-open a useful cast.
            if (lastUsedSlot.effect != null)
            {
                int cost = GetCost(lastUsedSlot.effect);
                if (wallet == cost)
                    StartCoroutine(DeferredToast($"{abilityName} ready again — {walletCue}", 1.8f, 1.4f));
            }

            lastUsedSlot = null;
            lastSpentCost = 0;
        }
    }

    public void OnMoveMade()
    {
        if (!isNebulaActive)
        {
            RefreshAffordance();
            return;
        }

        nebulaMovesRemaining--;

        // First free-stack burn teaches that the window is the spend, not the cards.
        if (!shownFirstNebulaBurnTip
            && ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.NebulaFirstBurn))
        {
            shownFirstNebulaBurnTip = true;
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.NebulaFirstBurn);
            PlayFeedbackToast.Ensure()?.Show("Free stack — no move cost under Nebula", 2.0f);
        }

        if (nebulaMovesRemaining == 2)
        {
            string msg = "Nebula: 2 free moves left";
            if (manager != null)
            {
                int stakeNow = manager.GetCurrentWinStake(out int starsNow);
                if (starsNow >= 2) msg += $" · still protecting {stakeNow}c";
            }
            PlayFeedbackToast.Ensure()?.Show(msg, 1.4f);
            int walletNow = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
            if (walletNow >= AbilityEconomy.PullCostDefault && BoardHasLegalPull())
            {
                StartCoroutine(DeferredToast(
                    $"Pull still works under Nebula · {AbilityEconomy.WalletCue(walletNow)}", 1.8f, 1.3f));
            }
        }

        if (nebulaMovesRemaining == 1 && !warnedNebulaLastMove)
        {
            warnedNebulaLastMove = true;
            string lastMsg = "Nebula: last free move — spend it on a dig";
            if (manager != null)
            {
                int stakeNow = manager.GetCurrentWinStake(out int starsNow);
                if (starsNow >= 2 && stakeNow > 0)
                    lastMsg += $" · still protecting {stakeNow}c";
            }
            PlayFeedbackToast.Ensure()?.Show(lastMsg, 1.6f);
        }

        if (nebulaMovesRemaining <= 0)
        {
            isNebulaActive = false;
            if (CelestialVFXManager.Instance != null) CelestialVFXManager.Instance.PlayNebulaEffect(false);
            if (AudioManager.Instance != null) AudioManager.Instance.TransitionToCosmic(false, 2.0f);
            if (CelestialJuiceManager.Instance != null) CelestialJuiceManager.Instance.SetNebulaJuice(false, 2.0f);
            Vector3 nebulaPos = manager != null && manager.stockPile != null
                ? manager.stockPile.position
                : transform.position;
            NebulaExpireWhoosh.Play(nebulaPos);
            FeelFeedback.Ensure()?.PlayHintFallback();
            string fadeMsg = "Nebula fades — category rules return";
            if (manager != null)
            {
                int stakeHeld = manager.GetCurrentWinStake(out int starsHeld);
                if (starsHeld >= 3 && stakeHeld > 0)
                    fadeMsg = $"Nebula fades — stake held at 3★ ({stakeHeld}c)";
                else if (starsHeld >= 2 && stakeHeld > 0)
                    fadeMsg = $"Nebula fades — still {stakeHeld}c @{starsHeld}★";
            }
            PlayFeedbackToast.Ensure()?.Show(fadeMsg, 1.8f);
            // Soft follow-up if Pull can finish the cleanup.
            int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
            if (wallet >= AbilityEconomy.PullCostDefault && BoardHasLegalPull())
            {
                StartCoroutine(DeferredToast(
                    $"Pull ({AbilityEconomy.PullCostDefault}) can tidy tops · {AbilityEconomy.WalletCue(wallet)}", 2.0f, 1.5f));
            }
            else if (AbilityEconomy.IsNearMiss(wallet, AbilityEconomy.PullCostDefault) && BoardHasLegalPull())
            {
                StartCoroutine(DeferredToast(
                    $"Tops ready — {AbilityEconomy.Shortfall(wallet, AbilityEconomy.PullCostDefault)} more for Pull", 2.0f, 1.5f));
            }
        }

        UpdateUI();
    }

    public void OnMoveUndone(bool wasNebulaActive, int nebulaMovesBeforeMove)
    {
        if (!wasNebulaActive)
        {
            RefreshAffordance();
            return;
        }

        bool needsReactivate = !isNebulaActive;
        isNebulaActive = true;
        nebulaMovesRemaining = nebulaMovesBeforeMove;
        warnedNebulaLastMove = nebulaMovesRemaining <= 1;

        if (needsReactivate)
        {
            if (CelestialVFXManager.Instance != null) CelestialVFXManager.Instance.PlayNebulaEffect(true);
            if (AudioManager.Instance != null) AudioManager.Instance.TransitionToCosmic(true, 0.5f);
            if (CelestialJuiceManager.Instance != null) CelestialJuiceManager.Instance.SetNebulaJuice(true, 0.5f);
            if (ProgressionManager.Instance != null
                && !ProgressionManager.Instance.HasSeenTip(AbilityTips.NebulaUndo))
            {
                ProgressionManager.Instance.MarkTipSeen(AbilityTips.NebulaUndo);
                PlayFeedbackToast.Ensure()?.Show("Undo restored Nebula — free stacks are back", 2.0f);
            }
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
        bool hasMysteries = BoardHasMysteries();
        bool hasPull = BoardHasLegalPull();

        foreach (var slot in abilities)
        {
            if (slot == null || slot.effect == null) continue;

            int cost = GetCost(slot.effect);
            bool isNebulaSlot = slot.effect is NebulaAbility;
            bool isSight = slot.effect is AstralSightAbility;
            bool isPull = slot.effect is GravitationalPullAbility;
            bool sealedPull = voidModeActive && isPull;
            bool nebulaRunning = isNebulaSlot && isNebulaActive;
            bool canAfford = !sealedPull && wallet >= cost;
            bool canCast = canAfford && !nebulaRunning;

            // Context: only spotlight abilities that can do something right now.
            bool useful = true;
            if (sealedPull) useful = false;
            else if (isSight) useful = hasMysteries;
            else if (isPull) useful = hasPull;
            // Nebula stays a general reorganization lever when affordable.

            if (slot.chargeText != null && slot.chargeText != spendFlashLabel)
            {
                if (sealedPull)
                {
                    slot.chargeText.text = "SEALED";
                    slot.chargeText.color = new Color(0.55f, 0.5f, 0.7f, 0.9f);
                }
                else if (nebulaRunning)
                {
                    slot.chargeText.text = nebulaMovesRemaining == 1
                        ? "1 left"
                        : $"{nebulaMovesRemaining} left";
                    // Coral on last free move so the dig window reads as urgent.
                    slot.chargeText.color = nebulaMovesRemaining <= 1
                        ? new Color(1f, 0.55f, 0.75f, 1f)
                        : new Color(0.75f, 0.55f, 1f, 1f);
                }
                else
                {
                    bool nearMissCost = AbilityEconomy.IsNearMiss(wallet, cost);
                    slot.chargeText.text = AbilityEconomy.CostGlyph(cost, wallet);
                    if (canAfford && useful)
                        slot.chargeText.color = new Color(1f, 0.92f, 0.55f, 1f);
                    else if (canAfford)
                        slot.chargeText.color = new Color(0.85f, 0.85f, 0.7f, 0.9f);
                    else if (nearMissCost)
                        // Warm near-miss: one category clear away.
                        slot.chargeText.color = new Color(1f, 0.72f, 0.42f, 0.95f);
                    else
                        slot.chargeText.color = new Color(0.65f, 0.65f, 0.7f, 0.85f);
                }
            }

            if (slot.buttonJuice != null)
            {
                bool nearMiss = !sealedPull && !canAfford && useful && AbilityEconomy.IsNearMiss(wallet, cost);
                bool shouldPulse = !sealedPull && (nebulaRunning || (canCast && useful) || nearMiss);
                slot.buttonJuice.SetAffordable(!sealedPull && (canCast || nebulaRunning));
                // SetPulse after SetAffordable — unaffordable path clears pulse first.
                slot.buttonJuice.SetPulse(shouldPulse);
                if (nearMiss)
                    slot.buttonJuice.SetNearMissWarm(true);
                if (nebulaRunning)
                    slot.buttonJuice.SetNebulaActiveTint(true);
                else if (isNebulaSlot)
                    slot.buttonJuice.SetNebulaActiveTint(false);

                // Faster when ready; urgent when Nebula can still protect a slipping stake;
                // slow tease when one category clear away.
                int untilDrop = (isNebulaSlot && canCast && !nebulaRunning && manager != null)
                    ? manager.MovesUntilStarDrop()
                    : -1;
                bool stakePressure = untilDrop >= 0 && untilDrop <= 2;
                if (nebulaRunning && nebulaMovesRemaining <= 1)
                    slot.buttonJuice.pulseSpeed = 3.6f;
                else if (stakePressure)
                    slot.buttonJuice.pulseSpeed = 3.4f;
                else if (shouldPulse && canCast && useful)
                    slot.buttonJuice.pulseSpeed = 2.8f;
                else if (nearMiss)
                    slot.buttonJuice.pulseSpeed = 1.35f;
                else if (shouldPulse)
                    slot.buttonJuice.pulseSpeed = 2.0f;
            }

            Button button = slot.buttonJuice != null
                ? slot.buttonJuice.GetComponent<Button>()
                : null;
            if (button != null && !nebulaRunning)
                button.interactable = true;
        }

        int protectStake = 0;
        int protectStars = 0;
        if (isNebulaActive && manager != null)
            protectStake = manager.GetCurrentWinStake(out protectStars);
        NebulaStatusHud.Ensure()?.Refresh(
            isNebulaActive, nebulaMovesRemaining, protectStake, protectStars, nebulaWindowSize);
    }

    private bool BoardHasMysteries()
    {
        if (CardRegistry.Instance == null) return false;
        foreach (var display in CardRegistry.Instance.GetAllCards())
        {
            if (display != null && display.IsMystery && display.gameObject.activeInHierarchy)
                return true;
        }
        return false;
    }

    private bool BoardHasLegalPull()
    {
        if (manager == null) return false;

        if (manager.waste != null && manager.waste.Count > 0 && manager.wastePile != null)
        {
            CardData top = manager.waste[manager.waste.Count - 1];
            if (CanCardReachAnyFoundation(top)) return true;
        }

        if (manager.tableaus == null || manager.tableauPiles == null) return false;
        for (int i = 0; i < manager.tableaus.Length && i < manager.tableauPiles.Length; i++)
        {
            if (manager.tableaus[i] == null || manager.tableaus[i].Count == 0) continue;
            CardData top = manager.tableaus[i][manager.tableaus[i].Count - 1];
            if (CanCardReachAnyFoundation(top)) return true;
        }
        return false;
    }

    private bool CanCardReachAnyFoundation(CardData card)
    {
        if (card == null || manager.foundationPiles == null || manager.foundations == null) return false;
        for (int f = 0; f < manager.foundationPiles.Length; f++)
        {
            if (manager.foundationPiles[f] == null || !manager.foundationPiles[f].gameObject.activeSelf) continue;
            Pile pile = manager.foundationPiles[f].GetComponent<Pile>();
            if (pile != null && pile.isLocked) continue;
            CardCategory? cat = manager.foundationCategories != null && f < manager.foundationCategories.Length
                ? manager.foundationCategories[f]
                : null;
            if (SolitaireRules.CanMoveToFoundation(card, manager.foundations[f], cat))
                return true;
        }
        return false;
    }

    private void PopCoinHud(bool gained)
    {
        if (hudCoinText == null) return;
        if (coinPopRoutine != null) StopCoroutine(coinPopRoutine);
        coinPopRoutine = StartCoroutine(CoinPopRoutine(gained));
    }

    private IEnumerator CoinPopRoutine(bool gained)
    {
        Transform t = hudCoinText.transform;
        Vector3 baseScale = Vector3.one;
        Color baseColor = hudCoinText.color;
        Color flash = gained ? new Color(1f, 0.95f, 0.45f, 1f) : new Color(1f, 0.55f, 0.45f, 1f);
        float dur = 0.28f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / dur);
            float punch = 1f + 0.22f * Mathf.Sin(u * Mathf.PI);
            t.localScale = baseScale * punch;
            hudCoinText.color = Color.Lerp(flash, baseColor, u);
            yield return null;
        }
        t.localScale = baseScale;
        hudCoinText.color = baseColor;
        coinPopRoutine = null;
    }

    private void TryShowFirstAbilityTip()
    {
        if (shownFirstAbilityTip) return;
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.HasSeenTip(AbilityTips.EconomyIntro)) return;

        shownFirstAbilityTip = true;
        StartCoroutine(DeferredAbilityTip());
    }

    private IEnumerator DeferredAbilityTip()
    {
        yield return new WaitForSecondsRealtime(1.2f);
        if (ProgressionManager.Instance == null) yield break;
        if (ProgressionManager.Instance.HasSeenTip(AbilityTips.EconomyIntro)) yield break;

        ProgressionManager.Instance.MarkTipSeen(AbilityTips.EconomyIntro);
        PlayFeedbackToast.Ensure()?.Show(
            $"Astral Coins fuel abilities — {AbilityEconomy.TierCostsLine()}", 3.2f);
        StartCoroutine(DeferredToast(
            $"Hold a button for details · category clears pay +{AbilityEconomy.CategoryClearDrip} mid-hand", 2.6f, 3.4f));
    }

    private void TryShowSightAffordableTip(int previousCoins, int coins)
    {
        // Only celebrate a real cross (e.g. after drip/refund). Starter wallets
        // already cover Sight — don't latch the flag on first HUD paint.
        if (!AbilityEconomy.CrossedCost(previousCoins, coins, AbilityEconomy.SightCostDefault))
            return;
        if (shownSightAffordableTip) return;
        shownSightAffordableTip = true;

        if (ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.SightAffordable))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.SightAffordable);
            // Delay so category-clear coin toasts aren't overwritten.
            StartCoroutine(DeferredToast(
                $"Sight ready ({AbilityEconomy.SightCostDefault}) — reveal mysteries anytime", 2.4f, 1.3f));
        }
    }

    private void TryShowPullAffordableTip(int previousCoins, int coins)
    {
        if (!AbilityEconomy.CrossedCost(previousCoins, coins, AbilityEconomy.PullCostDefault))
            return;
        if (shownPullAffordableTip) return;
        shownPullAffordableTip = true;

        if (ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.PullAffordable))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.PullAffordable);
            StartCoroutine(DeferredToast(
                $"Pull ready ({AbilityEconomy.PullCostDefault}) — auto-sort legal tops", 2.4f, 1.3f));
        }
    }

    private void TryShowNebulaAffordableTip(int previousCoins, int coins)
    {
        // Prefer a real cross so a mid-hand drip owns the unlock toast.
        if (previousCoins >= 0
            && !AbilityEconomy.CrossedCost(previousCoins, coins, AbilityEconomy.NebulaCostDefault))
            return;
        if (coins < AbilityEconomy.NebulaCostDefault) return;
        if (shownNebulaAffordableTip) return;
        shownNebulaAffordableTip = true;
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.HasSeenTip(AbilityTips.NebulaAffordable)) return;

        ProgressionManager.Instance.MarkTipSeen(AbilityTips.NebulaAffordable);
        StartCoroutine(DeferredToast(
            $"Nebula ready ({AbilityEconomy.NebulaCostDefault}) — free stacks when you need a dig", 2.8f, 1.3f));
    }

    private void TryShowBrokeTip(int previousCoins, int coins)
    {
        // Soft recovery beat when a drip/refund brings the wallet back after going broke.
        if (shownBrokeTipThisDeal
            && previousCoins == 0
            && coins > 0
            && ProgressionManager.Instance != null
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.BackInCoins))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.BackInCoins);
            StartCoroutine(DeferredToast(
                $"Back in coins — {AbilityEconomy.WalletCue(coins)}", 1.8f, 0.7f));
        }

        if (shownBrokeTipThisDeal) return;
        if (previousCoins < AbilityEconomy.SightCostDefault) return;
        if (coins > 0) return;

        shownBrokeTipThisDeal = true;
        string refill = manager != null
            ? $"Out of coins — clear a category (+{AbilityEconomy.CategoryClearDrip}) or win (stake {manager.GetCurrentWinStake(out _)}c)"
            : $"Out of Astral Coins — clear a category (+{AbilityEconomy.CategoryClearDrip}) or win to refill";
        StartCoroutine(DeferredToast(refill, 2.6f, 0.9f));
    }

    /// <summary>Tease the next ability when a drip leaves the player 1–2 coins short.</summary>
    private void TryShowNearMissTip(int previousCoins, int coins)
    {
        if (coins <= previousCoins || previousCoins < 0) return;
        if (ProgressionManager.Instance == null) return;

        if (AbilityEconomy.IsNearMiss(coins, AbilityEconomy.SightCostDefault)
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.NearSight))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.NearSight);
            StartCoroutine(DeferredToast(
                $"Almost — {AbilityEconomy.Shortfall(coins, AbilityEconomy.SightCostDefault)} more for Sight", 1.8f, 1.6f));
            return;
        }

        if (coins >= AbilityEconomy.SightCostDefault
            && AbilityEconomy.IsNearMiss(coins, AbilityEconomy.PullCostDefault)
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.NearPull))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.NearPull);
            StartCoroutine(DeferredToast(
                $"Almost — {AbilityEconomy.Shortfall(coins, AbilityEconomy.PullCostDefault)} more for Pull", 2.0f, 1.6f));
            return;
        }

        if (coins >= AbilityEconomy.PullCostDefault
            && AbilityEconomy.IsNearMiss(coins, AbilityEconomy.NebulaCostDefault)
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.NearNebula))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.NearNebula);
            StartCoroutine(DeferredToast(
                $"Almost — {AbilityEconomy.Shortfall(coins, AbilityEconomy.NebulaCostDefault)} more for Nebula", 2.2f, 1.6f));
        }
    }

    /// <summary>When refusing a cast, name why the board still wants that ability.</summary>
    private string RefuseBoardCue(AbilityEffect effect)
    {
        if (effect is AstralSightAbility && BoardHasMysteries())
            return "mysteries waiting";
        if (effect is GravitationalPullAbility && BoardHasLegalPull())
            return "legal tops waiting";
        if (effect is NebulaAbility && !isNebulaActive)
            return "dig window waiting";
        return null;
    }

    private void TryShowMysteriesSightTip()
    {
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.HasSeenTip(AbilityTips.MysteriesSight)) return;
        if (!BoardHasMysteries()) return;

        int coins = ProgressionManager.Instance.GetCoins();
        if (coins < AbilityEconomy.SightCostDefault) return;

        ProgressionManager.Instance.MarkTipSeen(AbilityTips.MysteriesSight);
        StartCoroutine(DeferredToast(
            $"Mysteries on the board — Sight ({AbilityEconomy.SightCostDefault}) reveals them", 2.6f, 2.0f));
    }

    private void TryShowFirstRefuseTip(int shortfall)
    {
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.HasSeenTip(AbilityTips.FirstRefuse)) return;
        ProgressionManager.Instance.MarkTipSeen(AbilityTips.FirstRefuse);
        string follow = shortfall > 0 && shortfall <= 2
            ? $"Category clears pay +{AbilityEconomy.CategoryClearDrip} mid-hand — abilities stay fundable"
            : "Wins and category clears restock Astral Coins · hold a button for costs";
        StartCoroutine(DeferredToast(follow, 2.4f, 1.8f));
    }

    private void TryShowFirstRefundTip()
    {
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.HasSeenTip(AbilityTips.FirstRefund)) return;
        ProgressionManager.Instance.MarkTipSeen(AbilityTips.FirstRefund);
        StartCoroutine(DeferredToast(
            "Failed casts always refund — try again when the board is ready", 2.4f, 1.7f));
    }

    /// <summary>When refusing a premium spend, point at a cheaper cast they can still afford.</summary>
    private string FindCheaperAffordableTip(int wallet, int refusedCost)
    {
        string best = null;
        int bestCost = int.MaxValue;
        foreach (var slot in abilities)
        {
            if (slot?.effect == null) continue;
            int c = GetCost(slot.effect);
            if (c >= refusedCost || c > wallet || c >= bestCost) continue;
            if (slot.effect is NebulaAbility && isNebulaActive) continue;
            if (slot.effect is AstralSightAbility && !BoardHasMysteries()) continue;
            if (slot.effect is GravitationalPullAbility && !BoardHasLegalPull()) continue;
            bestCost = c;
            best = $"try {AbilityEconomy.ShortName(slot.effect)} {AbilityEconomy.CostGlyph(c, wallet)}";
        }
        return best;
    }

    private void TryShowStakeHudTip()
    {
        if (ProgressionManager.Instance == null || manager == null) return;
        if (manager.activeLevel == null) return;

        int levelIndex = manager.levelManager != null ? manager.levelManager.currentLevelIndex : -2;
        bool isCampaign = levelIndex >= 0;
        bool boss = AbilityEconomy.IsBossLevel(manager.activeLevel.levelName, levelIndex);
        int prevBest = (isCampaign && ProgressionManager.Instance != null)
            ? ProgressionManager.Instance.GetStars(levelIndex)
            : 0;
        bool firstClear = !isCampaign || prevBest <= 0;

        if (boss && !ProgressionManager.Instance.HasSeenTip(AbilityTips.BossStake))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.BossStake);
            StartCoroutine(DeferredToast(
                $"Boss clear pays +{AbilityEconomy.BossBonus} Astral Coins on top of stars", 2.8f, 2.2f));
        }
        else if (firstClear && isCampaign
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.FirstClearStake))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.FirstClearStake);
            StartCoroutine(DeferredToast(
                $"First clear pays +{AbilityEconomy.FirstClearBonus} Astral Coins on top of stars", 2.6f, 2.2f));
        }
        else if (!firstClear && isCampaign
            && !ProgressionManager.Instance.HasSeenTip(AbilityTips.RevisitStake))
        {
            ProgressionManager.Instance.MarkTipSeen(AbilityTips.RevisitStake);
            StartCoroutine(DeferredToast(
                $"Revisit stake pays new ★ tiers only (else +{AbilityEconomy.RevisitConsolation} consolation)", 2.6f, 2.2f));
        }

        if (ProgressionManager.Instance.HasSeenTip(AbilityTips.StakeHud)) return;

        int stake = manager.GetCurrentWinStake(out _);
        if (stake <= 0) return;

        ProgressionManager.Instance.MarkTipSeen(AbilityTips.StakeHud);
        StartCoroutine(DeferredToast(
            $"Move counter shows your coin stake ({stake}c) — keep stars to earn more", 2.8f, 2.4f));
    }

    private IEnumerator DeferredToast(string message, float seconds, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        PlayFeedbackToast.Ensure()?.Show(message, seconds);
    }

    private IEnumerator FlashSpendCost(TextMeshProUGUI label, int cost)
    {
        yield return FlashCostLabel(label, $"-{cost}", new Color(1f, 0.45f, 0.4f, 1f), 0.48f);
        // Brief wallet beat so the spend lands as a balance change, not only −cost.
        int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
        yield return FlashCostLabel(label, wallet.ToString(), new Color(1f, 0.92f, 0.55f, 1f), 0.32f);
        costFlashRoutine = null;
    }

    private IEnumerator FlashRefundCost(TextMeshProUGUI label, int cost)
    {
        yield return FlashCostLabel(label, $"+{cost}", new Color(0.45f, 1f, 0.55f, 1f), 0.55f);
        int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
        yield return FlashCostLabel(label, wallet.ToString(), new Color(0.55f, 1f, 0.7f, 1f), 0.32f);
        costFlashRoutine = null;
    }

    /// <summary>Once: after a stake slip, point at Nebula as a move-counter pause if affordable.</summary>
    public void TryTipNebulaForStake()
    {
        if (isNebulaActive) return;
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.HasSeenTip(AbilityTips.StakeNebula)) return;
        int wallet = ProgressionManager.Instance.GetCoins();
        if (wallet < AbilityEconomy.NebulaCostDefault) return;

        ProgressionManager.Instance.MarkTipSeen(AbilityTips.StakeNebula);
        StartCoroutine(DeferredToast(
            $"Nebula ({AbilityEconomy.NebulaCostDefault}) pauses the move counter — protect the stake", 2.4f, 1.5f));
    }

    /// <summary>Once: after spending a Nebula-sized budget this deal, remind clears restock.</summary>
    private void TryShowSpentBudgetTip()
    {
        if (coinsSpentThisDeal < AbilityEconomy.NebulaCostDefault) return;
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.HasSeenTip(AbilityTips.SpentBudget)) return;

        ProgressionManager.Instance.MarkTipSeen(AbilityTips.SpentBudget);
        StartCoroutine(DeferredToast(
            $"Spent a Nebula's worth — category clears pay +{AbilityEconomy.CategoryClearDrip} mid-hand", 2.4f, 1.6f));
    }

    private IEnumerator FlashCostLabel(TextMeshProUGUI label, string text, Color color, float dur = 0.4f)
    {
        if (label == null) yield break;
        spendFlashLabel = label;
        label.text = text;
        label.color = color;
        float elapsed = 0f;
        Vector3 baseScale = Vector3.one;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / dur);
            label.transform.localScale = baseScale * (1f + 0.18f * Mathf.Sin(u * Mathf.PI));
            yield return null;
        }
        label.transform.localScale = baseScale;
        spendFlashLabel = null;
        UpdateUI();
    }

    private void TryMarkFirstCastTip(string tipId)
    {
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.HasSeenTip(tipId)) return;
        ProgressionManager.Instance.MarkTipSeen(tipId);
    }

    /// <summary>Brief lilac wash on tableaus so Nebula's free-stack rule reads immediately.</summary>
    private IEnumerator FlashNebulaBoardHint()
    {
        if (manager == null || manager.tableauPiles == null) yield break;
        Color lilac = new Color(0.72f, 0.48f, 1f, 0.45f);
        foreach (var pileTf in manager.tableauPiles)
        {
            if (pileTf == null) continue;
            Pile pile = pileTf.GetComponent<Pile>();
            pile?.SetHighlight(true, lilac);
        }
        yield return new WaitForSecondsRealtime(0.55f);
        if (manager != null) manager.ClearHighlights();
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

    /// <summary>True if the player spent net Astral Coins on abilities this deal.</summary>
    public bool SpentCoinsThisDeal => coinsSpentThisDeal > 0;

    /// <summary>Net coins spent on abilities this deal (refunds subtract).</summary>
    public int CoinsSpentThisDeal => coinsSpentThisDeal;

    public bool HasMysteriesOnBoard() => BoardHasMysteries();
    public bool HasLegalPullTargets() => BoardHasLegalPull();
}
