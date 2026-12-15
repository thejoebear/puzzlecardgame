using UnityEngine;

/// <summary>
/// Occasional soft shimmer on face-up mystery cards during play — sensory telegraph only.
/// </summary>
public class MysteryCardShimmer : MonoBehaviour
{
    public float interval = 4.5f;
    private float _nextAt;
    private SolitaireManager _manager;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var mgr = Object.FindFirstObjectByType<SolitaireManager>();
        if (mgr != null && mgr.GetComponent<MysteryCardShimmer>() == null)
            mgr.gameObject.AddComponent<MysteryCardShimmer>();
    }

    void Start()
    {
        _nextAt = Time.unscaledTime + Random.Range(2f, interval);
    }

    void Update()
    {
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + interval + Random.Range(0f, 1.5f);

        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (_manager == null) _manager = FindFirstObjectByType<SolitaireManager>();
        if (_manager == null) return;
        if (_manager.victoryPanel != null && _manager.victoryPanel.activeSelf) return;
        if (_manager.gameOverPanel != null && _manager.gameOverPanel.activeSelf) return;

        if (CardRegistry.Instance == null) return;
        foreach (var display in CardRegistry.Instance.GetAllCards())
        {
            if (display == null || !display.gameObject.activeInHierarchy) continue;
            if (!display.IsFaceUp || !display.IsMystery) continue;

            CelestialVFXManager.Ensure()?.PlayRevealShimmer(display.transform.position);
            break;
        }
    }
}
