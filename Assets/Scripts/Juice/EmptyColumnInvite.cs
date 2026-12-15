using UnityEngine;

/// <summary>
/// Soft invite spark on empty tableau columns when the player is idle mid-play.
/// Sensory only — does not suggest rules text (PR #9 owns celebration copy).
/// </summary>
public class EmptyColumnInvite : MonoBehaviour
{
    public float interval = 5.5f;
    private float _nextAt;
    private SolitaireManager _manager;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var mgr = Object.FindFirstObjectByType<SolitaireManager>();
        if (mgr != null && mgr.GetComponent<EmptyColumnInvite>() == null)
            mgr.gameObject.AddComponent<EmptyColumnInvite>();
    }

    void Start()
    {
        _nextAt = Time.unscaledTime + Random.Range(3f, interval);
    }

    void Update()
    {
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + interval + Random.Range(0f, 2f);

        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (_manager == null) _manager = FindFirstObjectByType<SolitaireManager>();
        if (_manager == null || _manager.tableaus == null || _manager.tableauPiles == null) return;
        if (_manager.victoryPanel != null && _manager.victoryPanel.activeSelf) return;
        if (_manager.gameOverPanel != null && _manager.gameOverPanel.activeSelf) return;

        for (int i = 0; i < _manager.tableaus.Length && i < _manager.tableauPiles.Length; i++)
        {
            if (_manager.tableaus[i] == null || _manager.tableaus[i].Count > 0) continue;
            if (_manager.tableauPiles[i] == null || !_manager.tableauPiles[i].gameObject.activeSelf) continue;
            Vector3 invitePos = _manager.tableauPiles[i].position;
            CelestialVFXManager.Ensure()?.PlaySoftSpark(invitePos);
            break;
        }
    }
}
