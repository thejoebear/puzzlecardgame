using UnityEngine;

/// <summary>
/// Soft spark on locked foundations while playing — reminds without copy.
/// </summary>
public class LockedPilePulse : MonoBehaviour
{
    public float interval = 4.8f;
    private float _nextAt;
    private SolitaireManager _manager;
    private int _cursor;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var mgr = Object.FindFirstObjectByType<SolitaireManager>();
        if (mgr != null && mgr.GetComponent<LockedPilePulse>() == null)
            mgr.gameObject.AddComponent<LockedPilePulse>();
    }

    void Start() => _nextAt = Time.unscaledTime + Random.Range(2f, interval);

    void Update()
    {
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + interval + Random.Range(0f, 1.5f);

        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (_manager == null) _manager = FindFirstObjectByType<SolitaireManager>();
        if (_manager == null || _manager.foundationPiles == null) return;
        if (_manager.victoryPanel != null && _manager.victoryPanel.activeSelf) return;
        if (_manager.gameOverPanel != null && _manager.gameOverPanel.activeSelf) return;

        int n = _manager.foundationPiles.Length;
        for (int step = 0; step < n; step++)
        {
            _cursor = (_cursor + 1) % n;
            var t = _manager.foundationPiles[_cursor];
            if (t == null) continue;
            var pile = t.GetComponent<Pile>();
            if (pile == null || !pile.isLocked) continue;
            CelestialVFXManager.Ensure()?.PlaySoftSpark(t.position);
            return;
        }
    }
}
