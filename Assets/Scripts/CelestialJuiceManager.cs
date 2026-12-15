using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;

public class CelestialJuiceManager : MonoBehaviour
{
    public static CelestialJuiceManager Instance;

    public Volume postProcessVolume;
    private Bloom bloom;
    private ChromaticAberration chromaticAberration;
    private ColorAdjustments colorAdjustments;

    private float baseBloomIntensity;
    private float baseChromaticIntensity;
    private Coroutine bloomPulseCoroutine;
    private Coroutine nebulaTransitionCoroutine;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // Use the runtime profile instance — sharedProfile mutates the project asset
        VolumeProfile profile = null;
        if (postProcessVolume != null)
            profile = postProcessVolume.profile != null ? postProcessVolume.profile : postProcessVolume.sharedProfile;

        if (profile != null)
        {
            profile.TryGet(out bloom);
            profile.TryGet(out chromaticAberration);
            profile.TryGet(out colorAdjustments);
        }

        if (bloom != null) baseBloomIntensity = bloom.intensity.value;
        if (chromaticAberration != null) baseChromaticIntensity = chromaticAberration.intensity.value;
        if (colorAdjustments != null) baseSaturation = colorAdjustments.saturation.value;
    }

    public void PulseBloom(float boost, float duration)
    {
        if (bloom == null) return;
        if (bloomPulseCoroutine != null) StopCoroutine(bloomPulseCoroutine);
        bloomPulseCoroutine = StartCoroutine(BloomPulseRoutine(boost, duration));
    }

    private IEnumerator BloomPulseRoutine(float boost, float duration)
    {
        float elapsed = 0;
        float targetIntensity = baseBloomIntensity + boost;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = duration > 0f ? elapsed / duration : 1f;
            bloom.intensity.value = Mathf.Lerp(targetIntensity, baseBloomIntensity, t);
            yield return null;
        }
        bloom.intensity.value = baseBloomIntensity;
        bloomPulseCoroutine = null;
    }

    public void SetNebulaJuice(bool active, float transitionTime = 1.0f)
    {
        if (nebulaTransitionCoroutine != null) StopCoroutine(nebulaTransitionCoroutine);
        nebulaTransitionCoroutine = StartCoroutine(NebulaTransitionRoutine(active, transitionTime));
    }

    private IEnumerator NebulaTransitionRoutine(bool active, float duration)
    {
        float elapsed = 0;
        float startChrom = chromaticAberration != null ? chromaticAberration.intensity.value : 0;
        float targetChrom = active ? 0.25f : baseChromaticIntensity;

        float startSat = colorAdjustments != null ? colorAdjustments.saturation.value : 0;
        float targetSat = active ? 30f : baseSaturation;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = duration > 0f ? elapsed / duration : 1f;
            if (chromaticAberration != null) chromaticAberration.intensity.value = Mathf.Lerp(startChrom, targetChrom, t);
            if (colorAdjustments != null) colorAdjustments.saturation.value = Mathf.Lerp(startSat, targetSat, t);
            yield return null;
        }

        if (chromaticAberration != null) chromaticAberration.intensity.value = targetChrom;
        if (colorAdjustments != null) colorAdjustments.saturation.value = targetSat;
        nebulaTransitionCoroutine = null;
    }

    public void PlayWinPulse()
    {
        PulseBloom(4.0f, 0.9f);
        if (chromaticAberration != null)
        {
            StopCoroutine(nameof(ChromKickRoutine));
            StartCoroutine(ChromKickRoutine(0.35f, 0.6f));
        }
        if (colorAdjustments != null)
        {
            StopCoroutine(nameof(SaturationKickRoutine));
            StartCoroutine(SaturationKickRoutine(baseSaturation + 25f, 0.8f));
        }
        StopCoroutine(nameof(WinBreatheRoutine));
        StartCoroutine(WinBreatheRoutine());
    }

    private IEnumerator WinBreatheRoutine()
    {
        // Slow second bloom swell so the constellation sequence feels alive.
        yield return new WaitForSeconds(0.55f);
        if (bloom == null) yield break;
        float elapsed = 0f;
        float duration = 1.4f;
        float peak = baseBloomIntensity + 1.6f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float wave = Mathf.Sin((elapsed / duration) * Mathf.PI);
            bloom.intensity.value = Mathf.Lerp(baseBloomIntensity, peak, wave);
            yield return null;
        }
        bloom.intensity.value = baseBloomIntensity;
    }

    public void PlayLoseDesat()
    {
        if (colorAdjustments != null)
        {
            StopCoroutine(nameof(SaturationKickRoutine));
            StartCoroutine(SaturationKickRoutine(baseSaturation - 35f, 1.1f));
        }
        if (chromaticAberration != null)
        {
            StopCoroutine(nameof(ChromKickRoutine));
            StartCoroutine(ChromKickRoutine(0.15f, 0.7f));
        }
    }

    private IEnumerator ChromKickRoutine(float peak, float duration)
    {
        float start = chromaticAberration.intensity.value;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float wave = Mathf.Sin(t * Mathf.PI);
            chromaticAberration.intensity.value = Mathf.Lerp(start, peak, wave);
            yield return null;
        }
        chromaticAberration.intensity.value = baseChromaticIntensity;
    }

    private IEnumerator SaturationKickRoutine(float target, float duration)
    {
        float start = colorAdjustments.saturation.value;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // Ease toward target then settle back to base.
            float sat = t < 0.35f
                ? Mathf.Lerp(start, target, t / 0.35f)
                : Mathf.Lerp(target, baseSaturation, (t - 0.35f) / 0.65f);
            colorAdjustments.saturation.value = sat;
            yield return null;
        }
        colorAdjustments.saturation.value = baseSaturation;
    }
}
