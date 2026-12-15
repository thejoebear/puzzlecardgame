using UnityEngine;

/// <summary>
/// Soft sensory cue when a foundation combo window expires unused.
/// Mid-play only — no celebration-panel copy (PR #9).
/// </summary>
public class ComboDecayWatcher : MonoBehaviour
{
    private FeelFeedback _feel;
    private int _lastSeenCombo;
    private float _armedUntil = -1f;
    private bool _decayFired;

    void Awake()
    {
        _feel = GetComponent<FeelFeedback>();
    }

    void Update()
    {
        if (_feel == null) _feel = FeelFeedback.Instance;
        if (_feel == null) return;

        int combo = _feel.FoundationComboStep;
        if (combo > 0)
        {
            _lastSeenCombo = combo;
            _armedUntil = _feel.ComboExpiresAt;
            _decayFired = false;
            return;
        }

        if (_decayFired || _lastSeenCombo < 1) return;
        if (_armedUntil < 0f) return;
        if (Time.unscaledTime < _armedUntil) return;

        _decayFired = true;
        _lastSeenCombo = 0;
        // Soft exhale — one decay whoosh (no stacked tick).
        if (_feel != null && _feel.sfxEnabled)
            ComboDecayWhoosh.Play();
        if (_feel != null && _feel.vfxEnabled)
            CelestialVFXManager.Ensure()?.PlaySoftSpark(transform.position);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var feel = FeelFeedback.Ensure();
        if (feel != null && feel.GetComponent<ComboDecayWatcher>() == null)
            feel.gameObject.AddComponent<ComboDecayWatcher>();
    }
}
