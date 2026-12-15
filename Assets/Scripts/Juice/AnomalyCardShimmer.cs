using UnityEngine;

/// <summary>
/// Idle shimmer on face-up anomaly cards during play — sensory telegraph, no rules.
/// </summary>
public class AnomalyCardShimmer : MonoBehaviour
{
    public float interval = 3.2f;
    private float _nextAt;
    private SolitaireManager _manager;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var mgr = Object.FindFirstObjectByType<SolitaireManager>();
        if (mgr != null && mgr.GetComponent<AnomalyCardShimmer>() == null)
            mgr.gameObject.AddComponent<AnomalyCardShimmer>();
    }

    void Start()
    {
        _nextAt = Time.unscaledTime + Random.Range(1.5f, interval);
    }

    void Update()
    {
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + interval + Random.Range(0f, 1.2f);

        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (_manager == null) _manager = FindFirstObjectByType<SolitaireManager>();
        if (_manager == null) return;
        if (_manager.victoryPanel != null && _manager.victoryPanel.activeSelf) return;
        if (_manager.gameOverPanel != null && _manager.gameOverPanel.activeSelf) return;

        if (CardRegistry.Instance == null) return;
        foreach (var display in CardRegistry.Instance.GetAllCards())
        {
            if (display == null || !display.gameObject.activeInHierarchy) continue;
            if (!display.IsFaceUp || display.IsMystery) continue;
            if (display.cardData == null || display.cardData.anomaly == AnomalyType.None) continue;

            CelestialVFXManager.Ensure()?.PlaySoftSpark(display.transform.position);
            // One card per tick keeps ambient budget low.
            break;
        }
    }
}
