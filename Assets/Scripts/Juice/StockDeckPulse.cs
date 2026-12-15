using UnityEngine;

/// <summary>
/// Soft scale pulse on stock deck thickness when nearly empty — sensory telegraph.
/// </summary>
public class StockDeckPulse : MonoBehaviour
{
    private SolitaireManager _manager;
    private float _phase;
    private Transform _thickness;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var mgr = Object.FindFirstObjectByType<SolitaireManager>();
        if (mgr != null && mgr.GetComponent<StockDeckPulse>() == null)
            mgr.gameObject.AddComponent<StockDeckPulse>();
    }

    void Update()
    {
        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (_manager == null) _manager = FindFirstObjectByType<SolitaireManager>();
        if (_manager == null || _manager.stockPile == null) return;
        if (_thickness == null)
        {
            var pile = _manager.stockPile.GetComponent<Pile>();
            if (pile != null && pile.deckThicknessVisual != null)
                _thickness = pile.deckThicknessVisual.transform;
        }
        if (_thickness == null) return;

        if (_manager.stock == null || _manager.stock.Count > 3 || _manager.stock.Count == 0)
        {
            _thickness.localScale = Vector3.one;
            return;
        }

        _phase += Time.unscaledDeltaTime * 3.2f;
        float s = 1f + Mathf.Sin(_phase) * 0.04f;
        _thickness.localScale = new Vector3(s, s, 1f);
    }
}
