using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Mixer")]
    public AudioMixer masterMixer;
    public AudioMixerSnapshot defaultSnapshot;
    public AudioMixerSnapshot cosmicSnapshot;

    [Header("Core Clips")]
    public AudioClip cardFlick;
    public AudioClip cardSnap;
    public AudioClip levelWin;
    public AudioClip errorBuzzer;
    public AudioClip celestialCleanup;

    [Header("Juice Clips (optional — procedural fallback if null)")]
    public AudioClip cardReveal;
    public AudioClip foundationLand;
    public AudioClip starPop;
    public AudioClip loseSting;
    public AudioClip uiClick;
    public AudioClip hintChime;
    public AudioClip categoryClearAlt;
    public AudioClip unlockChime;
    public AudioClip anomalySting;
    public AudioClip factDiscover;
    public AudioClip undoWhoosh;
    public AudioClip coinGain;
    public AudioClip comboTick;
    public AudioClip softWhoosh;
    public AudioClip capacityThunk;
    public AudioClip nearMiss;
    public AudioClip dealFlourish;
    public AudioClip nebulaTick;
    public AudioClip emptyStockGrit;
    public AudioClip dragCancelThud;
    public AudioClip abilitySight;
    public AudioClip abilityPull;
    public AudioClip cascadeTick;

    private AudioSource audioSource;
    private AudioSource musicSource;
    private AudioSource sfxSource;
    private AudioSource sfxVoiceB; // Overlap voice so combo ticks don't mute snaps
    private int _sfxVoiceFlip;
    private Dictionary<AudioClip, float> cooldowns = new Dictionary<AudioClip, float>();

    private const string MUSIC_VOL_KEY = "MusicVolume";
    private const string SFX_VOL_KEY = "SFXVolume";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            audioSource = gameObject.AddComponent<AudioSource>();
            musicSource = gameObject.AddComponent<AudioSource>();
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxVoiceB = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;

            if (masterMixer != null)
            {
                var musicGroups = masterMixer.FindMatchingGroups("Music");
                if (musicGroups.Length > 0) musicSource.outputAudioMixerGroup = musicGroups[0];

                var sfxGroups = masterMixer.FindMatchingGroups("SFX");
                if (sfxGroups.Length > 0)
                {
                    audioSource.outputAudioMixerGroup = sfxGroups[0];
                    sfxSource.outputAudioMixerGroup = sfxGroups[0];
                    sfxVoiceB.outputAudioMixerGroup = sfxGroups[0];
                }
            }

            // ProgressionManager may not exist yet in Awake; Start() re-applies from save
            LoadSettings();
            TryAutoWireJuiceClips();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Pulls from Resources/JuiceAudio when inspector slots are empty so scene rewiring is optional.
    /// </summary>
    private void TryAutoWireJuiceClips()
    {
        cardReveal = cardReveal != null ? cardReveal : Resources.Load<AudioClip>("JuiceAudio/card_reveal");
        foundationLand = foundationLand != null ? foundationLand : Resources.Load<AudioClip>("JuiceAudio/foundation_land");
        starPop = starPop != null ? starPop : Resources.Load<AudioClip>("JuiceAudio/star_pop");
        loseSting = loseSting != null ? loseSting : Resources.Load<AudioClip>("JuiceAudio/lose_sting");
        uiClick = uiClick != null ? uiClick : Resources.Load<AudioClip>("JuiceAudio/ui_click");
        hintChime = hintChime != null ? hintChime : Resources.Load<AudioClip>("JuiceAudio/hint_chime");
        categoryClearAlt = categoryClearAlt != null ? categoryClearAlt : Resources.Load<AudioClip>("JuiceAudio/category_clear");
        unlockChime = unlockChime != null ? unlockChime : Resources.Load<AudioClip>("JuiceAudio/unlock_chime");
        anomalySting = anomalySting != null ? anomalySting : Resources.Load<AudioClip>("JuiceAudio/anomaly_sting");
        factDiscover = factDiscover != null ? factDiscover : Resources.Load<AudioClip>("JuiceAudio/fact_discover");
        undoWhoosh = undoWhoosh != null ? undoWhoosh : Resources.Load<AudioClip>("JuiceAudio/undo_whoosh");
        coinGain = coinGain != null ? coinGain : Resources.Load<AudioClip>("JuiceAudio/coin_gain");
        comboTick = comboTick != null ? comboTick : Resources.Load<AudioClip>("JuiceAudio/combo_tick");
        softWhoosh = softWhoosh != null ? softWhoosh : Resources.Load<AudioClip>("JuiceAudio/soft_whoosh");
        capacityThunk = capacityThunk != null ? capacityThunk : Resources.Load<AudioClip>("JuiceAudio/capacity_thunk");
        nearMiss = nearMiss != null ? nearMiss : Resources.Load<AudioClip>("JuiceAudio/near_miss");
        dealFlourish = dealFlourish != null ? dealFlourish : Resources.Load<AudioClip>("JuiceAudio/deal_flourish");
        nebulaTick = nebulaTick != null ? nebulaTick : Resources.Load<AudioClip>("JuiceAudio/nebula_tick");
        emptyStockGrit = emptyStockGrit != null ? emptyStockGrit : Resources.Load<AudioClip>("JuiceAudio/empty_stock_grit");
        dragCancelThud = dragCancelThud != null ? dragCancelThud : Resources.Load<AudioClip>("JuiceAudio/drag_cancel_thud");
        abilitySight = abilitySight != null ? abilitySight : Resources.Load<AudioClip>("JuiceAudio/ability_sight");
        abilityPull = abilityPull != null ? abilityPull : Resources.Load<AudioClip>("JuiceAudio/ability_pull");
        cascadeTick = cascadeTick != null ? cascadeTick : Resources.Load<AudioClip>("JuiceAudio/cascade_tick");
    }

    private void LoadSettings()
    {
        float musicVol = 0.75f;
        float sfxVol = 0.75f;

        if (ProgressionManager.Instance != null)
        {
            var data = ProgressionManager.Instance.GetSaveData();
            if (data != null)
            {
                musicVol = data.musicVolume;
                sfxVol = data.sfxVolume;
            }
        }
        else
        {
            musicVol = PlayerPrefs.GetFloat(MUSIC_VOL_KEY, 0.75f);
            sfxVol = PlayerPrefs.GetFloat(SFX_VOL_KEY, 0.75f);
        }

        SetMusicVolume(musicVol);
        SetSFXVolume(sfxVol);
    }

    public void SetMusicVolume(float volume)
    {
        ApplyMusicVolume(volume);

        if (ProgressionManager.Instance != null)
        {
            var data = ProgressionManager.Instance.GetSaveData();
            if (data != null)
            {
                data.musicVolume = volume;
                ProgressionManager.Instance.SaveProgress();
            }
        }
        else
        {
            PlayerPrefs.SetFloat(MUSIC_VOL_KEY, volume);
            PlayerPrefs.Save();
        }
    }

    public void SetSFXVolume(float volume)
    {
        if (masterMixer != null)
        {
            masterMixer.SetFloat("SFXVolume", LinearToDecibel(volume));
        }
        else
        {
            audioSource.volume = volume;
            sfxSource.volume = volume;
        }

        if (ProgressionManager.Instance != null)
        {
            var data = ProgressionManager.Instance.GetSaveData();
            if (data != null)
            {
                data.sfxVolume = volume;
                ProgressionManager.Instance.SaveProgress();
            }
        }
        else
        {
            PlayerPrefs.SetFloat(SFX_VOL_KEY, volume);
            PlayerPrefs.Save();
        }
    }

    private void ApplyMusicVolume(float volume)
    {
        if (masterMixer != null)
            masterMixer.SetFloat("MusicVolume", LinearToDecibel(volume));
        else if (musicSource != null)
            musicSource.volume = volume;
    }

    private void ApplySFXVolume(float volume)
    {
        if (masterMixer != null)
            masterMixer.SetFloat("SFXVolume", LinearToDecibel(volume));
        else if (audioSource != null)
            audioSource.volume = volume;
    }

    private bool warnedMissingCosmicSnapshots;

    public void TransitionToCosmic(bool active, float duration = 1.0f)
    {
        if (active)
        {
            if (cosmicSnapshot != null)
            {
                cosmicSnapshot.TransitionTo(duration);
                return;
            }
        }
        else if (defaultSnapshot != null)
        {
            defaultSnapshot.TransitionTo(duration);
            return;
        }

        // Scene ships with null snapshots — fail soft once instead of silent no-op forever
        if (!warnedMissingCosmicSnapshots)
        {
            warnedMissingCosmicSnapshots = true;
            Debug.LogWarning("[AudioManager] defaultSnapshot/cosmicSnapshot unassigned; Nebula mixer transition skipped.");
        }
    }

    private float LinearToDecibel(float linear)
    {
        float dB;
        if (linear != 0)
            dB = 20.0f * Mathf.Log10(linear);
        else
            dB = -80.0f;
        return dB;
    }

    public float GetMusicVolume()
    {
        if (masterMixer != null && masterMixer.GetFloat("MusicVolume", out float value))
            return DecibelToLinear(value);
        return musicSource.volume;
    }

    public float GetSFXVolume()
    {
        if (masterMixer != null && masterMixer.GetFloat("SFXVolume", out float value))
            return DecibelToLinear(value);
        return audioSource.volume;
    }

    private float DecibelToLinear(float dB)
    {
        return Mathf.Pow(10.0f, dB / 20.0f);
    }

    public void PlayMusic(AudioClip clip)
    {
        if (BackgroundMusicManager.Instance != null)
        {
            BackgroundMusicManager.Instance.PlayMusicDirectly(clip);
            return;
        }

        if (musicSource.clip == clip) return;
        musicSource.clip = clip;
        musicSource.Play();
    }

    public void PlayCardFlick() => PlayCardFlick(1f);
    public void PlayCardFlick(float pitchMul) =>
        PlaySound(Resolve(cardFlick, ProceduralJuiceAudio.Flick), 0.9f * pitchMul, 1.1f * pitchMul, 0.03f);
    public void PlayCardSnap() => PlayCardSnap(1f);
    public void PlayCardSnap(float pitchMul) =>
        PlaySound(Resolve(cardSnap, ProceduralJuiceAudio.Snap), 0.95f * pitchMul, 1.05f * pitchMul, 0.05f);
    public void PlayLevelWin() => PlayOneShot(Resolve(levelWin, ProceduralJuiceAudio.Win));
    public void PlayError() => PlaySound(Resolve(errorBuzzer, ProceduralJuiceAudio.Error), 1.0f, 1.0f, 0.2f);
    public void PlayCelestialCleanup() => PlayOneShot(Resolve(celestialCleanup != null ? celestialCleanup : categoryClearAlt, ProceduralJuiceAudio.Clear));

    public void PlayCardReveal() => PlayCardReveal(1f);
    public void PlayCardReveal(float pitchMul) =>
        PlaySound(Resolve(cardReveal, ProceduralJuiceAudio.Reveal), 0.95f * pitchMul, 1.05f * pitchMul, 0.06f);
    public void PlayFoundationLand() => PlayFoundationLand(1f);

    public void PlayFoundationLand(float pitchMul)
    {
        float baseMin = 0.96f * pitchMul;
        float baseMax = 1.06f * pitchMul;
        PlaySound(Resolve(foundationLand, ProceduralJuiceAudio.Foundation), baseMin, baseMax, 0.04f);
    }
    public void PlayStarPop() => PlaySound(Resolve(starPop, ProceduralJuiceAudio.Star), 0.95f, 1.08f, 0.05f);
    public void PlayLose() => PlayOneShot(Resolve(loseSting, ProceduralJuiceAudio.Lose));
    public void PlayUiClick() => PlaySound(Resolve(uiClick, ProceduralJuiceAudio.UI), 0.98f, 1.02f, 0.04f);
    public void PlayHint() => PlaySound(Resolve(hintChime, ProceduralJuiceAudio.Hint), 0.97f, 1.03f, 0.15f);
    public void PlayUnlock() => PlayOneShot(Resolve(unlockChime, ProceduralJuiceAudio.Reveal));
    public void PlayAnomaly() => PlayOneShot(Resolve(anomalySting, ProceduralJuiceAudio.Clear));
    public void PlayFactDiscover() => PlaySound(Resolve(factDiscover, ProceduralJuiceAudio.Star), 0.97f, 1.05f, 0.12f);
    public void PlayUndo() => PlayUndo(1f);
    public void PlayUndo(float pitchMul) =>
        PlaySound(Resolve(undoWhoosh, ProceduralJuiceAudio.Flick), 0.92f * pitchMul, 1.0f * pitchMul, 0.06f);
    public void PlayCoinGain() => PlaySound(Resolve(coinGain, ProceduralJuiceAudio.Star), 0.96f, 1.06f, 0.06f);

    public void PlayComboTick(int step)
    {
        float pitch = 1f + Mathf.Clamp(step, 0, 6) * 0.07f;
        // Alternate voice so ticks can overlap foundation snaps mid-combo.
        PlaySoundOnVoice(Resolve(comboTick, ProceduralJuiceAudio.Star), pitch * 0.98f, pitch * 1.04f, 0.04f);
    }

    public void PlaySoftWhoosh()
    {
        if (!SoftWhooshCap.AllowAny()) return;
        PlaySound(Resolve(softWhoosh, ProceduralJuiceAudio.WhooshBright), 0.9f, 1.05f, 0.08f);
    }
    /// <summary>Bright air whoosh — Sight / cascade accents.</summary>
    public void PlaySoftWhooshBright()
    {
        if (!SoftWhooshCap.AllowBright()) return;
        PlaySound(Resolve(softWhoosh, ProceduralJuiceAudio.WhooshBright), 0.98f, 1.08f, 0.07f);
    }
    /// <summary>Deep air whoosh — Pull / soft drag-cancel thud.</summary>
    public void PlaySoftWhooshDeep()
    {
        if (!SoftWhooshCap.AllowDeep()) return;
        PlaySound(Resolve(softWhoosh, ProceduralJuiceAudio.WhooshDeep), 0.88f, 0.98f, 0.1f);
    }
    public void PlayCapacityThunk() =>
        PlaySound(Resolve(capacityThunk, ProceduralJuiceAudio.Snap), 0.92f, 1.0f, 0.12f);
    public void PlayNearMiss() =>
        PlaySound(Resolve(nearMiss, ProceduralJuiceAudio.Error), 0.95f, 1.05f, 0.15f);
    public void PlayDealFlourish() =>
        PlaySound(Resolve(dealFlourish, ProceduralJuiceAudio.Hint), 0.98f, 1.02f, 0.2f);
    public void PlayNebulaTick(int step)
    {
        float pitch = 1f + Mathf.Clamp(step, 0, 5) * 0.06f;
        PlaySoundOnVoice(Resolve(nebulaTick, ProceduralJuiceAudio.Nebula), pitch * 0.97f, pitch * 1.03f, 0.05f);
    }

    public void PlayEmptyStockGrit() =>
        PlaySound(Resolve(emptyStockGrit, ProceduralJuiceAudio.Grit), 0.95f, 1.02f, 0.18f);
    public void PlayDragCancelThud() =>
        PlaySound(Resolve(dragCancelThud, ProceduralJuiceAudio.Thud), 0.92f, 1.0f, 0.1f);
    public void PlayAbilitySight() =>
        PlaySound(Resolve(abilitySight, ProceduralJuiceAudio.Sight), 0.98f, 1.05f, 0.12f);
    public void PlayAbilityPull() =>
        PlaySound(Resolve(abilityPull, ProceduralJuiceAudio.Pull), 0.9f, 1.0f, 0.12f);
    public void PlayCascadeTick(int step)
    {
        float pitch = 1f + Mathf.Clamp(step, 0, 8) * 0.055f;
        PlaySoundOnVoice(Resolve(cascadeTick, ProceduralJuiceAudio.Cascade), pitch * 0.98f, pitch * 1.03f, 0.03f);
    }

    private static AudioClip Resolve(AudioClip preferred, AudioClip fallback)
    {
        return preferred != null ? preferred : fallback;
    }

    private void PlaySound(AudioClip clip, float minPitch, float maxPitch, float cooldown = 0.05f)
    {
        if (clip == null) return;

        if (cooldowns.ContainsKey(clip) && Time.time < cooldowns[clip])
        {
            return;
        }

        sfxSource.pitch = Random.Range(minPitch, maxPitch);
        sfxSource.PlayOneShot(clip);

        cooldowns[clip] = Time.time + cooldown;
    }

    private void PlaySoundOnVoice(AudioClip clip, float minPitch, float maxPitch, float cooldown = 0.04f)
    {
        if (clip == null) return;
        if (cooldowns.ContainsKey(clip) && Time.time < cooldowns[clip])
            return;

        var voice = (_sfxVoiceFlip++ % 2 == 0 || sfxVoiceB == null) ? sfxSource : sfxVoiceB;
        voice.pitch = Random.Range(minPitch, maxPitch);
        voice.PlayOneShot(clip);
        cooldowns[clip] = Time.time + cooldown;
    }

    private void PlayOneShot(AudioClip clip)
    {
        if (clip == null) return;
        audioSource.pitch = 1.0f;
        audioSource.PlayOneShot(clip);
    }
}
