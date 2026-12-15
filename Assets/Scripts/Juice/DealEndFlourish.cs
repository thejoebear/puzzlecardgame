using UnityEngine;

/// <summary>
/// Soft flourish after the opening deal settles — mid-play board wake-up.
/// Does not touch celebration panel copy (PR #9).
/// </summary>
public class DealEndFlourish : MonoBehaviour
{
    private SolitaireManager _manager;
    private int _lastStock = -1;
    private bool _armed;
    private float _fireAt = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var mgr = Object.FindFirstObjectByType<SolitaireManager>();
        if (mgr != null && mgr.GetComponent<DealEndFlourish>() == null)
            mgr.gameObject.AddComponent<DealEndFlourish>();
    }

    void LateUpdate()
    {
        if (_manager == null) _manager = FindFirstObjectByType<SolitaireManager>();
        if (_manager == null || _manager.stock == null) return;

        int stock = _manager.stock.Count;
        // Deal typically drains stock into tableaus — arm when stock drops sharply from a high count.
        if (_lastStock > 20 && stock < _lastStock - 5)
        {
            _armed = true;
            _fireAt = Time.unscaledTime + 0.55f;
        }
        _lastStock = stock;

        if (!_armed || Time.unscaledTime < _fireAt) return;
        _armed = false;

        Vector3 pos = _manager.tableauPiles != null && _manager.tableauPiles.Length > 0 && _manager.tableauPiles[0] != null
            ? _manager.tableauPiles[_manager.tableauPiles.Length / 2].position
            : transform.position;
        // Visual settle only — DealFanfare owns the deal flourish SFX.
        CelestialVFXManager.Ensure()?.PlayRevealShimmer(pos);
        CelestialVFXManager.Ensure()?.PlaySoftSpark(pos);
        ComboRingVfx.Ensure()?.Pulse(pos, 1);
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.1f, 0.3f);
    }
}
