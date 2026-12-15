using UnityEngine;

/// <summary>
/// Soft spark under a face-down tableau top when the player idles nearby mid-play.
/// Sensory telegraph for upcoming flips — no rules / no celebration copy.
/// </summary>
public class FaceDownStackPeek : MonoBehaviour
{
    public float interval = 6.5f;
    private float _nextAt;
    private SolitaireManager _manager;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var mgr = Object.FindFirstObjectByType<SolitaireManager>();
        if (mgr != null && mgr.GetComponent<FaceDownStackPeek>() == null)
            mgr.gameObject.AddComponent<FaceDownStackPeek>();
    }

    void Start() => _nextAt = Time.unscaledTime + Random.Range(3f, interval);

    void Update()
    {
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + interval + Random.Range(0f, 2f);

        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (_manager == null) _manager = FindFirstObjectByType<SolitaireManager>();
        if (_manager == null || _manager.tableauPiles == null) return;
        if (_manager.victoryPanel != null && _manager.victoryPanel.activeSelf) return;
        if (_manager.gameOverPanel != null && _manager.gameOverPanel.activeSelf) return;

        for (int i = 0; i < _manager.tableauPiles.Length; i++)
        {
            var pile = _manager.tableauPiles[i];
            if (pile == null || pile.childCount == 0) continue;
            // Top card face-down = peek spark under it.
            var top = pile.GetChild(pile.childCount - 1).GetComponent<CardDisplay>();
            if (top == null || top.IsFaceUp) continue;
            Vector3 peekPos = top.transform.position + Vector3.down * 12f;
            CelestialVFXManager.Ensure()?.PlaySoftSpark(peekPos);
            break;
        }
    }
}
