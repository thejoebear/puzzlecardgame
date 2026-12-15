using UnityEngine;

/// <summary>
/// Soft tick each move while Nebula is active — countdown feel without UI copy.
/// </summary>
public class NebulaMoveTick : MonoBehaviour
{
    private AbilitySystem _abilities;
    private int _lastRemaining = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var host = FeelFeedback.Ensure();
        if (host != null && host.GetComponent<NebulaMoveTick>() == null)
            host.gameObject.AddComponent<NebulaMoveTick>();
    }

    void Update()
    {
        if (_abilities == null) _abilities = FindFirstObjectByType<AbilitySystem>();
        if (_abilities == null) return;

        if (!_abilities.isNebulaActive)
        {
            _lastRemaining = -1;
            return;
        }

        int rem = _abilities.nebulaMovesRemaining;
        if (rem == _lastRemaining) return;
        if (_lastRemaining >= 0 && rem < _lastRemaining)
        {
            if (FeelFeedback.Instance == null || FeelFeedback.Instance.sfxEnabled)
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayNebulaTick(Mathf.Max(0, 4 - rem));
            }
            var mgr = FindFirstObjectByType<SolitaireManager>();
            Vector3 pos = mgr != null && mgr.stockPile != null ? mgr.stockPile.position : transform.position;
            if (FeelFeedback.Instance == null || FeelFeedback.Instance.vfxEnabled)
            {
                CelestialVFXManager.Ensure()?.PlaySoftSpark(pos);
                if (rem <= 1) ComboRingVfx.Ensure()?.Pulse(pos, 1);
            }
            MobileHaptics.Light();
        }
        _lastRemaining = rem;
    }
}
