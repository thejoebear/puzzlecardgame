using UnityEngine;

/// <summary>
/// Extra sensory beat the first time any foundation receives a card this deal.
/// Mid-play only — no celebration-panel copy (PR #9).
/// </summary>
public class FoundationFirstLand : MonoBehaviour
{
    private bool _fired;
    private SolitaireManager _manager;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var host = FeelFeedback.Ensure();
        if (host != null && host.GetComponent<FoundationFirstLand>() == null)
            host.gameObject.AddComponent<FoundationFirstLand>();
    }

    void Update()
    {
        if (_manager == null) _manager = FindFirstObjectByType<SolitaireManager>();
        if (_manager == null) return;

        // Reset when a new deal starts (no cards on foundations).
        int total = 0;
        if (_manager.foundations != null)
        {
            for (int i = 0; i < _manager.foundations.Length; i++)
                if (_manager.foundations[i] != null) total += _manager.foundations[i].Count;
        }

        if (total == 0)
        {
            _fired = false;
            return;
        }

        if (_fired) return;
        _fired = true;

        Vector3 pos = _manager.foundationPiles != null && _manager.foundationPiles.Length > 0 && _manager.foundationPiles[0] != null
            ? _manager.foundationPiles[0].position
            : transform.position;
        // Visual only — CardLand / FoundationUnlock own foundation SFX.
        CelestialVFXManager.Ensure()?.PlayStarIgnite(pos);
        ComboRingVfx.Ensure()?.Pulse(pos, 2);
    }
}
