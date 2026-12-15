using UnityEngine;

/// <summary>
/// Soft sparkle on afford-able ability buttons so the bar feels charged.
/// </summary>
public class AbilityAffordShimmer : MonoBehaviour
{
    public float interval = 2.8f;
    private float _nextAt;
    private AbilitySystem _system;

    void Awake()
    {
        _system = GetComponent<AbilitySystem>();
        if (_system == null) _system = FindFirstObjectByType<AbilitySystem>();
        _nextAt = Time.unscaledTime + 1.5f;
    }

    void Update()
    {
        if (_system == null || Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + interval;

        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (ProgressionManager.Instance == null) return;
        if (ProgressionManager.Instance.GetCoins() < _system.chargeCost) return;

        foreach (var slot in _system.abilities)
        {
            if (slot?.buttonJuice == null) continue;
            if (!slot.buttonJuice.gameObject.activeInHierarchy) continue;
            CelestialVFXManager.Ensure()?.PlaySoftSpark(slot.buttonJuice.transform.position);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var sys = Object.FindFirstObjectByType<AbilitySystem>();
        if (sys != null && sys.GetComponent<AbilityAffordShimmer>() == null)
            sys.gameObject.AddComponent<AbilityAffordShimmer>();
    }
}
