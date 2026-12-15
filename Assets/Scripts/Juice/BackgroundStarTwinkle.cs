using UnityEngine;

/// <summary>
/// Occasional ambient twinkle on the background starfield while playing.
/// Cheap mood juice — respects FeelFeedback.vfxEnabled / ReducedMotion.
/// </summary>
public class BackgroundStarTwinkle : MonoBehaviour
{
    public float minInterval = 2.5f;
    public float maxInterval = 5.5f;
    private float _nextAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var vfx = Object.FindFirstObjectByType<CelestialVFXManager>();
        if (vfx != null && vfx.GetComponent<BackgroundStarTwinkle>() == null)
            vfx.gameObject.AddComponent<BackgroundStarTwinkle>();
    }

    void Start()
    {
        _nextAt = Time.unscaledTime + Random.Range(minInterval, maxInterval);
    }

    void Update()
    {
        if (Time.unscaledTime < _nextAt) return;

        // Densify ambient twinkles while a foundation combo is live.
        float min = minInterval;
        float max = maxInterval;
        if (FeelFeedback.Instance != null && FeelFeedback.Instance.FoundationComboStep >= 1)
        {
            min *= 0.45f;
            max *= 0.5f;
        }
        // Also densify while clear-streak window is live.
        if (FeelFeedback.Instance != null && FeelFeedback.Instance.ClearComboStep >= 1)
        {
            min *= 0.7f;
            max *= 0.75f;
        }
        _nextAt = Time.unscaledTime + Random.Range(min, max);

        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        var vfx = CelestialVFXManager.Instance;
        if (vfx == null) return;

        Vector3 origin = vfx.backgroundContainer != null ? vfx.backgroundContainer.position : vfx.transform.position;
        Vector3 pos = origin + (Vector3)(Random.insideUnitCircle * Random.Range(80f, 320f));
        vfx.PlaySoftSpark(pos);
    }
}
