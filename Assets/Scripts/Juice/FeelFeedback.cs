using UnityEngine;
using System.Collections;

/// <summary>
/// Single entry point for feel-good juice: SFX + VFX + haptics + post pulses.
/// Does not touch solitaire rules, LevelData, or economy — only sensory feedback.
/// </summary>
public class FeelFeedback : MonoBehaviour
{
    public static FeelFeedback Instance { get; private set; }

    [Header("Toggles")]
    public bool sfxEnabled = true;
    public bool vfxEnabled = true;
    public bool hapticsEnabled = true;
    public bool postEnabled = true;

    [Header("Combo")]
    public float comboWindowSeconds = 2.2f;
    public int maxComboSteps = 5;
    public float clearComboWindowSeconds = 8f;
    private int _foundationCombo;
    private float _lastFoundationLandAt = -999f;
    private int _clearCombo;
    private float _lastClearAt = -999f;
    private float _nextFactDiscoverAt;
    private int _undoStreak;
    private float _lastUndoAt = -999f;
    private int _revealStreak;
    private float _lastRevealAt = -999f;
    private int _cascadeStep;
    private float _lastCascadeAt = -999f;

    /// <summary>Active foundation combo step (0 = window open but no streak yet).</summary>
    public int FoundationComboStep => _foundationCombo;

    /// <summary>Unscaled time when the current foundation combo window expires.</summary>
    public float ComboExpiresAt => _lastFoundationLandAt + comboWindowSeconds;

    public int ClearComboStep => _clearCombo;
    public float ClearExpiresAt => _lastClearAt + clearComboWindowSeconds;

    public static FeelFeedback Ensure()
    {
        if (Instance != null) return Instance;
        var existing = FindFirstObjectByType<FeelFeedback>();
        if (existing != null)
        {
            Instance = existing;
            Instance.ApplyReducedMotionPrefs();
            return Instance;
        }

        var go = new GameObject(nameof(FeelFeedback));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<FeelFeedback>();
        Instance.ApplyReducedMotionPrefs();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ApplyReducedMotionPrefs();
    }

    public void ApplyReducedMotionPrefs()
    {
        if (PlayerPrefs.GetInt("ReducedMotion", 0) == 0) return;
        vfxEnabled = false;
        postEnabled = false;
        hapticsEnabled = false;
        // Keep SFX — audio still orients the player when motion is reduced.
    }

    private int _dealIndex;

    public void BeginDealSequence()
    {
        _dealIndex = 0;
        FirstMoveOfDeal.Ensure()?.NoteDealBegan();
        EmptyStockGritEscalate.Ensure()?.Reset();
        RapidInvalidGrit.Ensure()?.Reset();
        RapidTapFeedback.Ensure()?.Reset();
    }

    public void CardDeal(Vector3 worldPos)
    {
        float pitch = 1f + Mathf.Min(_dealIndex, 24) * 0.012f;
        int index = _dealIndex;
        _dealIndex++;
        if (sfxEnabled && AudioManager.Instance != null) AudioManager.Instance.PlayCardFlick(pitch);
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlayDealSparkle(worldPos);
            DealCardStagger.OnDeal(index, worldPos);
        }
        if (sfxEnabled) DealStaggerWhoosh.OnDeal(index, worldPos);
        else if (vfxEnabled) DealStaggerSpark.MaybePlay(index, worldPos);
        if (hapticsEnabled) MobileHaptics.Light();
        NotePlayInput();
    }

    public void CardFlick()
    {
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayCardFlick();
        if (hapticsEnabled) MobileHaptics.Light();
        NotePlayInput();
    }

    public void WasteDraw(Vector3 worldPos)
    {
        WasteDraw(worldPos, 1);
    }

    public void WasteDraw(Vector3 worldPos, int wasteDepth)
    {
        // One clear draw beat: pitched flick + single spark.
        float pitch = 1f + Mathf.Clamp(wasteDepth - 1, 0, 8) * 0.018f;
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayCardFlick(pitch);
        if (vfxEnabled)
            CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        if (hapticsEnabled) MobileHaptics.Light();
        EmptyStockGritEscalate.Ensure()?.Reset();
        NotePlayInput();
    }

    public void StackLift(Vector3 worldPos, int stackSize)
    {
        if (stackSize < 2) return;
        // One clear lift beat: pitched flick + trail; fan only for tall stacks.
        float pitch = 0.94f + Mathf.Clamp(stackSize, 2, 8) * 0.02f;
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayCardFlick(pitch);
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.EmitDragTrail(worldPos);
            if (stackSize >= 4) DragLiftStackFan.Play(worldPos, stackSize);
        }
        if (hapticsEnabled && stackSize >= 3) MobileHaptics.Medium();
    }

    public void CardLand(bool toFoundation, Vector3 worldPos, int stackSize = 1)
    {
        float pitch = 1f;
        if (toFoundation)
        {
            if (Time.unscaledTime - _lastFoundationLandAt <= comboWindowSeconds)
                _foundationCombo = Mathf.Min(_foundationCombo + 1, maxComboSteps);
            else
                _foundationCombo = 0;
            _lastFoundationLandAt = Time.unscaledTime;
            pitch = 1f + _foundationCombo * 0.06f + Mathf.Clamp(stackSize - 1, 0, 6) * 0.02f;
        }
        else
        {
            _foundationCombo = 0;
            pitch = 1f + Mathf.Clamp(stackSize - 1, 0, 6) * 0.015f;
        }

        // Foundation: land snap on first; cascade window defers SFX to FoundationCascadeTick.
        bool foundationCascadeActive = toFoundation && (Time.unscaledTime - _lastCascadeAt <= 0.55f);
        if (sfxEnabled && AudioManager.Instance != null)
        {
            if (toFoundation && !foundationCascadeActive) AudioManager.Instance.PlayFoundationLand(pitch);
            else if (!toFoundation) AudioManager.Instance.PlayCardSnap(pitch);
        }

        if (vfxEnabled)
        {
            var vfx = CelestialVFXManager.Ensure();
            if (toFoundation)
            {
                vfx?.PlayFoundationBurst(worldPos);
                FoundationLandDust.Play(worldPos);
            }
            else vfx?.PlaySoftSpark(worldPos);
            if (stackSize >= 3)
                vfx?.PlayRevealShimmer(worldPos);
        }

        if (postEnabled && toFoundation)
        {
            float bloom = 1.2f + _foundationCombo * 0.25f;
            if (CelestialJuiceManager.Instance != null)
                CelestialJuiceManager.Instance.PulseBloom(bloom, 0.25f);
            else if (JuiceManager.Instance != null)
                JuiceManager.Instance.PulseBloom(2.0f + _foundationCombo * 0.3f, 0.3f);
        }

        if (hapticsEnabled)
        {
            if (toFoundation) MobileHaptics.ComboStep(_foundationCombo);
            else if (stackSize >= 3) MobileHaptics.Medium(); // reserved; no coarse buzz yet
            else MobileHaptics.Light();
        }

        // Combo amp stays lean: banner + ring. FoundationCascadeTick owns the SFX ladder.
        if (toFoundation && _foundationCombo >= 1)
        {
            ComboBannerJuice.Ensure()?.ShowCombo(_foundationCombo);
            ComboRingVfx.Ensure()?.Pulse(worldPos, _foundationCombo);
            if (vfxEnabled && _foundationCombo >= 3)
                FoundationComboSparks.Play(worldPos, _foundationCombo);
        }
        else if (!toFoundation && stackSize >= 4)
        {
            ComboRingVfx.Ensure()?.Pulse(worldPos, 1);
            StackLandThud.MaybePlay(stackSize, worldPos);
        }

        if (toFoundation)
            FoundationCascadeTick(worldPos);

        FirstMoveOfDeal.Ensure()?.NoteLand(worldPos);

        // Foundation combo already owns the tick ladder; rapid-tap covers tableau/waste chains.
        if (!toFoundation)
            RapidTapFeedback.Ensure()?.RegisterSuccess(worldPos);
        _undoStreak = 0;
        NotePlayInput();
    }

    /// <summary>
    /// Rising cascade ticks for rapid foundation lands (gravity pull / auto-move chains).
    /// </summary>
    public void FoundationCascadeTick(Vector3 worldPos)
    {
        if (Time.unscaledTime - _lastCascadeAt <= 0.55f)
            _cascadeStep = Mathf.Min(_cascadeStep + 1, 8);
        else
            _cascadeStep = 0;
        _lastCascadeAt = Time.unscaledTime;

        if (_cascadeStep < 1) return;
        // One clear cascade beat: rising tick + capped spark; finale only at peak.
        if (sfxEnabled && AudioManager.Instance != null)
            FoundationCascadeSfxCap.Play(_cascadeStep);
        if (vfxEnabled && _cascadeStep >= 2)
            FoundationCascadeSparkCap.Play(worldPos, _cascadeStep);
        if (_cascadeStep >= 6)
            CascadeFinaleBloom.MaybePlay(_cascadeStep, worldPos);
        if (hapticsEnabled)
            FoundationCascadeHapticCap.MaybePlay(_cascadeStep);
    }

    /// <summary>
    /// Soft tick as a foundation fills toward its category size — mid-play only.
    /// </summary>
    public void FoundationProgress(SolitaireManager manager, int foundationIndex, Vector3 worldPos)
    {
        if (manager == null) return;
        if (foundationIndex < 0 || foundationIndex >= manager.foundations.Length) return;
        var cat = manager.foundationCategories[foundationIndex];
        if (cat == null) return;
        if (!manager.activeCategorySizes.TryGetValue(cat.Value, out int target) || target <= 1) return;

        int count = manager.foundations[foundationIndex].Count;
        float fill01 = Mathf.Clamp01(count / (float)target);
        // Milestone ticks at ~1/3 and ~2/3 — avoid spamming every card.
        bool milestone = count == Mathf.CeilToInt(target / 3f) || count == Mathf.CeilToInt(target * 2f / 3f);
        if (!milestone && count < target) return;
        if (count >= target) return; // category-clear juice owns the finish.

        // Visual milestone only — CardLand / cascade own foundation SFX.
        if (vfxEnabled)
            FoundationProgressRing.Play(worldPos, fill01);
        if (hapticsEnabled) MobileHaptics.SoftSuccess();
    }

    public void DragLift(Vector3 worldPos)
    {
        // One clear lift beat: flick + spark.
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayCardFlick();
        if (vfxEnabled) CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        if (hapticsEnabled) MobileHaptics.Light();
        NotePlayInput();
    }

    public void DragTrail(Vector3 worldPos)
    {
        if (!vfxEnabled) return;
        CelestialVFXManager.Ensure()?.EmitDragTrail(worldPos);
    }

    public void ResetCombos()
    {
        _foundationCombo = 0;
        _lastFoundationLandAt = -999f;
        _clearCombo = 0;
        _lastClearAt = -999f;
        _lastStockLowWarned = -1;
        _cascadeStep = 0;
        _lastCascadeAt = -999f;
        RapidTapFeedback.Ensure()?.Reset();
        RapidInvalidGrit.Ensure()?.Reset();
    }

    public void CardReveal(Vector3 worldPos)
    {
        CardReveal(worldPos, null);
    }

    public void CardReveal(Vector3 worldPos, CardDisplay display)
    {
        if (Time.unscaledTime - _lastRevealAt <= 0.55f)
            _revealStreak = Mathf.Min(_revealStreak + 1, 5);
        else
            _revealStreak = 0;
        _lastRevealAt = Time.unscaledTime;

        float pitch = 1f + _revealStreak * 0.05f;
        if (sfxEnabled && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayCardReveal(pitch);
            SoftWhooshOnRevealStreak.MaybePlay(_revealStreak);
        }
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlayRevealShimmer(worldPos);
            RevealStreakRing.MaybePlay(worldPos, _revealStreak);
        }
        if (hapticsEnabled) MobileHaptics.SoftSuccess();
        if (display != null) AnomalyRevealTick.MaybePlay(display);
        NotePlayInput();
    }

    public void MysteryReveal(Vector3 worldPos)
    {
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayCardReveal();
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlayRevealShimmer(worldPos);
            CelestialVFXManager.Ensure()?.PlayStarIgnite(worldPos);
        }
        if (postEnabled && CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.5f, 0.35f);
        if (hapticsEnabled) MobileHaptics.SoftSuccess();
        NotePlayInput();
    }

    public void InvalidMove(Vector3 worldPos)
    {
        int brokenStep = Mathf.Max(_foundationCombo, _clearCombo);
        bool brokeCombo = brokenStep > 0;
        int brokenCascade = _cascadeStep;
        if (sfxEnabled && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayError();
            if (brokeCombo) AudioManager.Instance.PlaySoftWhoosh();
        }
        if (vfxEnabled)
        {
            InvalidMoveDustCap.Play(worldPos, brokeCombo);
            if (brokeCombo) ComboBreakTrail.Play(worldPos, brokenStep);
            if (ScreenShake.Instance != null)
                ScreenShake.Instance.Shake(brokeCombo ? 0.16f : 0.12f, brokeCombo ? 0.16f : 0.12f);
        }
        CascadeStepReset.MaybePlay(brokenCascade, worldPos);
        if (hapticsEnabled)
        {
            MobileHaptics.Error();
            CascadeBreakHaptic.MaybePlay(brokenCascade);
        }
        RapidInvalidGrit.Ensure()?.Register(worldPos);
        if (brokeCombo) ResetCombos();
        else
        {
            _cascadeStep = 0;
            _lastCascadeAt = -999f;
        }
    }

    private float _nextEmptyStockGritAt;

    /// <summary>Gritty dead-click when stock and waste are both empty.</summary>
    public void EmptyStockGrit(Vector3 worldPos)
    {
        if (Time.unscaledTime < _nextEmptyStockGritAt) return;
        _nextEmptyStockGritAt = Time.unscaledTime + 0.22f;
        int streak = EmptyStockGritEscalate.Ensure()?.Register() ?? 0;
        // One clear reject beat: grit SFX + grit VFX + escalate haptic/shake.
        if (sfxEnabled && AudioManager.Instance != null)
        {
            EmptyStockClickCount.OnGrit(streak);
            AudioManager.Instance.PlayEmptyStockGrit();
        }
        if (vfxEnabled)
        {
            EmptyStockGritVfx.Burst(worldPos);
            if (ScreenShake.Instance != null)
                ScreenShake.Instance.Shake(0.1f + streak * 0.02f, 0.1f + streak * 0.02f);
        }
        if (hapticsEnabled) MobileHapticsEmptyStock.Play(streak);
        NotePlayInput();
    }

    /// <summary>Soft thud when a drag is cancelled / rejected home.</summary>
    public void DragCancelThud(Vector3 worldPos)
    {
        DragCancelThud(worldPos, 1);
    }

    public void DragCancelThud(Vector3 worldPos, int stackSize)
    {
        // One clear reject beat: soft thud + spark; tall stacks get fan + medium haptic.
        if (sfxEnabled && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayDragCancelThud();
            DragCancelThudDepth.MaybePlay(stackSize);
        }
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
            if (stackSize >= 3)
                DragCancelStackFan.Play(worldPos, stackSize);
        }
        if (hapticsEnabled) DragCancelHapticDepth.Play(stackSize);
        NotePlayInput();
    }

    public void NearMiss(Vector3 worldPos)
    {
        // One clear almost-valid reject: near-miss SFX + ring.
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayNearMiss();
        if (vfxEnabled) NearMissRing.Play(worldPos);
        if (hapticsEnabled) MobileHaptics.Light();
    }

    public void DoubleTapCue(Vector3 worldPos)
    {
        // One clear cue: UI click + spark.
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayUiClick();
        if (vfxEnabled) CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        if (hapticsEnabled) MobileHaptics.Light();
    }

    public void CategoryClear(Vector3 worldPos, bool isFinalClear)
    {
        if (Time.unscaledTime - _lastClearAt <= clearComboWindowSeconds)
            _clearCombo = Mathf.Min(_clearCombo + 1, 4);
        else
            _clearCombo = 0;
        _lastClearAt = Time.unscaledTime;

        // One clear clear-beat: cleanup SFX + burst + bloom; streak banner if climbing.
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayCelestialCleanup();
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlayCategoryClearBurst(worldPos);
            if (ScreenShake.Instance != null)
                ScreenShake.Instance.Shake(isFinalClear ? 0.22f : 0.18f, isFinalClear ? 0.16f : 0.14f);
        }
        if (postEnabled && CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom((isFinalClear ? 3.0f : 2.4f) + _clearCombo * 0.35f, 0.45f);
        if (hapticsEnabled) MobileHaptics.ClearStreak(_clearCombo);
        if (_clearCombo >= 1)
        {
            ComboBannerJuice.Ensure()?.ShowClearStreak(_clearCombo);
            ComboRingVfx.Ensure()?.Pulse(worldPos, _clearCombo + 1);
        }
        NotePlayInput();
        // Clears break foundation-land combos into a fresh beat.
        _foundationCombo = 0;
    }

    public void StockRecycle(Vector3 worldPos)
    {
        StockRecycle(worldPos, 0);
    }

    public void StockRecycle(Vector3 worldPos, int wasteCount)
    {
        // One clear recycle beat: unlock (depth spark/tick owned by RecycleWhooshDepth).
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayUnlock();
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlayRevealShimmer(worldPos);
            ComboRingVfx.Ensure()?.Pulse(worldPos, wasteCount >= 8 ? 2 : 1);
            RecycleSettleDust.Play(worldPos, wasteCount);
            if (ScreenShake.Instance != null) ScreenShake.Instance.Shake(0.1f, 0.08f);
        }
        if (postEnabled && CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.1f + Mathf.Clamp(wasteCount, 0, 10) * 0.02f, 0.3f);
        if (hapticsEnabled) MobileHaptics.SoftSuccess();
        RecycleWhooshDepth.Ensure()?.Play(wasteCount, worldPos);
        EmptyStockGritEscalate.Ensure()?.Reset();
        NotePlayInput();
    }

    private int _lastStockLowWarned = -1;

    /// <summary>Soft telegraph when stock is nearly empty mid-play.</summary>
    public void StockLowWarn(Vector3 worldPos, int remaining)
    {
        if (remaining > 3 || remaining < 0) return;
        // Fire once per remaining-count threshold so draws don't chime-spam.
        if (remaining == _lastStockLowWarned) return;
        _lastStockLowWarned = remaining;
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayHint();
        if (vfxEnabled)
            CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        if (hapticsEnabled) MobileHaptics.Light();
    }

    public void HintShown(Vector3 from, Vector3 to)
    {
        if (sfxEnabled && AudioManager.Instance != null) AudioManager.Instance.PlayHint();
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.ShowStarlightPath(from, to);
            HintPathSparkle.Ensure()?.Arm(from, to);
        }
        if (hapticsEnabled) MobileHaptics.Light();
    }

    public void PlayHintFallback()
    {
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayHint();
        if (hapticsEnabled) MobileHaptics.Light();
    }

    public void HintMiss(Vector3 worldPos)
    {
        HintMissGrit.Play(worldPos);
        NotePlayInput();
    }

    public void FoundationUnlock(Vector3 worldPos)
    {
        // One clear unlock beat: unlock chime + shimmer + bloom.
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayUnlock();
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlayRevealShimmer(worldPos);
            ComboRingVfx.Ensure()?.Pulse(worldPos, 2);
        }
        if (postEnabled && CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.3f, 0.3f);
        if (hapticsEnabled) MobileHaptics.SoftSuccess();
        NotePlayInput();
    }

    private float _nextDragNearAt;

    public void DragNearTarget(Vector3 worldPos)
    {
        if (Time.unscaledTime < _nextDragNearAt) return;
        _nextDragNearAt = Time.unscaledTime + 0.28f;
        if (sfxEnabled) DragNearTick.Play();
        if (vfxEnabled) CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
    }

    public void AbilityCast(Vector3 worldPos)
    {
        // Generic fallback — prefer Sight/Pull/Nebula-specific whooshes.
        AbilityCastSight(worldPos);
    }

    public void AbilityCastSight(Vector3 worldPos)
    {
        // One clear Sight beat: bright cast SFX + focus + soft bloom/haptic.
        if (sfxEnabled && AudioManager.Instance != null && AbilityCastSfxCap.AllowCast())
            AudioManager.Instance.PlayAbilitySight();
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlayFocusEffect(worldPos);
            ComboRingVfx.Ensure()?.Pulse(worldPos, 2);
        }
        if (postEnabled) AbilityCastBloom.Sight();
        if (hapticsEnabled) MobileHaptics.SoftSuccess();
        NotePlayInput();
    }

    public void AbilityCastPull(Vector3 worldPos)
    {
        // One clear Pull beat: deep cast SFX + gravity + medium bloom/haptic.
        if (sfxEnabled && AudioManager.Instance != null && AbilityCastSfxCap.AllowCast())
            AudioManager.Instance.PlayAbilityPull();
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlayGravityEffect(worldPos);
            ComboRingVfx.Ensure()?.Pulse(worldPos, 2);
            if (ScreenShake.Instance != null) ScreenShake.Instance.Shake(0.12f, 0.1f);
        }
        if (postEnabled) AbilityCastBloom.Pull();
        if (hapticsEnabled) MobileHaptics.Medium();
        NotePlayInput();
    }

    public void NebulaEngage(Vector3 worldPos)
    {
        // One clear Nebula beat: soft whoosh + ignite + heavy bloom/haptic (Sight/Pull own cast voices).
        if (sfxEnabled && AudioManager.Instance != null && AbilityCastSfxCap.AllowCast())
            AudioManager.Instance.PlaySoftWhoosh();
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlayStarIgnite(worldPos);
            ComboRingVfx.Ensure()?.Pulse(worldPos, 3);
            NebulaEngageDust.Play(worldPos);
        }
        if (postEnabled) AbilityCastBloom.Nebula();
        if (hapticsEnabled) MobileHaptics.Anomaly();
        NotePlayInput();
    }

    public void UiClick()
    {
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayUiClick();
        if (hapticsEnabled) MobileHaptics.Light();
        NotePlayInput();
    }

    public void StarIgnite(Vector3 worldPos)
    {
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayStarPop();
        if (vfxEnabled) CelestialVFXManager.Ensure()?.PlayStarIgnite(worldPos);
        if (hapticsEnabled) MobileHaptics.StarIgnite();
    }

    public void WinStart()
    {
        // Sensory settle only — celebration UI/copy/CTAs owned by PR #9.
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayLevelWin();
        if (vfxEnabled) CelestialVFXManager.Ensure()?.PlayWinFanfareBurst();
        if (postEnabled && CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PlayWinPulse();
        if (hapticsEnabled) MobileHaptics.WinCelebration();
        NotePlayInput();
    }

    public void LoseStart()
    {
        // Sensory settle only — celebration UI/copy/CTAs owned by PR #9.
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayLose();
        if (vfxEnabled) CelestialVFXManager.Ensure()?.PlayLoseDim();
        if (postEnabled && CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PlayLoseDesat();
        if (hapticsEnabled) MobileHaptics.Lose();
        NotePlayInput();
    }

    public void FlashPileHighlight(Pile pile, float duration)
    {
        if (!vfxEnabled || pile == null) return;
        StartCoroutine(FlashPileRoutine(pile, duration));
    }

    private IEnumerator FlashPileRoutine(Pile pile, float duration)
    {
        yield return new WaitForSeconds(duration);
        if (pile != null) pile.SetHighlight(false);
    }

    public void NotePlayInput()
    {
        IdleHintPulse.Ensure()?.NoteInput();
    }

    void Update()
    {
        MobileHaptics.Tick();
    }

    public void AnomalyTrigger(Vector3 worldPos)
    {
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayAnomaly();
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlayFocusEffect(worldPos);
            if (ScreenShake.Instance != null) ScreenShake.Instance.Shake(0.2f, 0.15f);
        }
        if (postEnabled && CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(3.0f, 0.8f);
        if (hapticsEnabled) MobileHaptics.Anomaly();
        NotePlayInput();
    }

    public void UndoMove(Vector3 worldPos)
    {
        if (Time.unscaledTime - _lastUndoAt <= 1.4f)
            _undoStreak = Mathf.Min(_undoStreak + 1, 5);
        else
            _undoStreak = 0;
        _lastUndoAt = Time.unscaledTime;

        // Descending pitch ladder for rapid undos — sensory rewind feel.
        float pitch = 1f - _undoStreak * 0.05f;
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayUndo(pitch);
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
            if (_undoStreak >= 2) UndoEncoreSpark.Play(worldPos, _undoStreak);
        }
        if (hapticsEnabled) UndoStreakHaptic.Play(_undoStreak);
        ResetCombos();
        NotePlayInput();
    }

    public void AutoMoveTrail(Vector3 from, Vector3 to)
    {
        AutoMoveTrail(from, to, false);
    }

    public void AutoMoveTrail(Vector3 from, Vector3 to, bool toFoundation)
    {
        // Visual trail only — CardLand owns the drop SFX when the move settles.
        if (!vfxEnabled) return;
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        vfx.EmitDragTrail(from);
        vfx.EmitDragTrail(Vector3.Lerp(from, to, 0.5f));
        vfx.EmitDragTrail(to);
        if (toFoundation)
        {
            vfx.PlaySoftSpark(to);
            ComboRingVfx.Ensure()?.Pulse(to, 1);
        }
    }

    public void LockedPileReject(Vector3 worldPos)
    {
        // One clear reject: error + grit puff.
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayError();
        if (vfxEnabled)
        {
            CelestialVFXManager.Ensure()?.PlayErrorPuff(worldPos);
            if (ScreenShake.Instance != null) ScreenShake.Instance.Shake(0.08f, 0.06f);
        }
        if (hapticsEnabled) MobileHaptics.Error();
    }

    public void FactDiscovered(Vector3 worldPos)
    {
        // Category clears discover many facts at once — one juice beat is enough.
        if (Time.unscaledTime < _nextFactDiscoverAt) return;
        _nextFactDiscoverAt = Time.unscaledTime + 0.35f;
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayFactDiscover();
        if (vfxEnabled) CelestialVFXManager.Ensure()?.PlayStarIgnite(worldPos);
        if (hapticsEnabled) MobileHaptics.SoftSuccess();
    }

    public void StarThresholdWarn(Vector3 worldPos)
    {
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayHint();
        if (vfxEnabled) CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        if (hapticsEnabled) MobileHaptics.Light();
    }

    public void CoinsGained(int amount, Vector3 worldPos)
    {
        if (amount <= 0) return;
        if (sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlayCoinGain();
        if (vfxEnabled) CelestialVFXManager.Ensure()?.PlayStarIgnite(worldPos);
        if (hapticsEnabled) MobileHaptics.SoftSuccess();
        CoinHudJuice.PulseAll(amount);
    }

    public void CoinsSpent(int amount, Vector3 worldPos)
    {
        if (amount <= 0) return;
        if (sfxEnabled && AudioManager.Instance != null) AudioManager.Instance.PlayUiClick();
        if (vfxEnabled) CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        CoinHudJuice.PulseAll(-amount);
    }

}
