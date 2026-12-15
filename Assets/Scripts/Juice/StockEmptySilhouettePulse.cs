using UnityEngine;

/// <summary>
/// Soft pulse on stock silhouette when empty (recycle affordance) — mid-play only.
/// </summary>
public class StockEmptySilhouettePulse : MonoBehaviour
{
    private SolitaireManager _manager;
    private float _phase;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var mgr = Object.FindFirstObjectByType<SolitaireManager>();
        if (mgr != null && mgr.GetComponent<StockEmptySilhouettePulse>() == null)
            mgr.gameObject.AddComponent<StockEmptySilhouettePulse>();
    }

    void Update()
    {
        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (_manager == null) _manager = FindFirstObjectByType<SolitaireManager>();
        if (_manager == null || _manager.stockPile == null) return;
        if (_manager.stock != null && _manager.stock.Count > 0) return;
        if (_manager.waste == null || _manager.waste.Count == 0) return; // grit owns total-empty

        var pile = _manager.stockPile.GetComponent<Pile>();
        if (pile == null || pile.silhouetteImage == null || !pile.silhouetteImage.gameObject.activeSelf) return;

        _phase += Time.unscaledDeltaTime * 2.4f;
        float a = 0.2f + Mathf.Sin(_phase) * 0.08f;
        Color c = pile.silhouetteImage.color;
        c.a = a;
        pile.silhouetteImage.color = c;
    }
}
