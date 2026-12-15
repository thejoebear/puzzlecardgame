using UnityEngine;

/// <summary>
/// Soft exhale when a category-clear streak window expires unused.
/// Mid-play only — no celebration-panel copy (PR #9).
/// </summary>
public class ClearStreakDecay : MonoBehaviour
{
    private FeelFeedback _feel;
    private int _lastClear;
    private float _armedUntil = -1f;
    private bool _decayFired;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var feel = FeelFeedback.Ensure();
        if (feel != null && feel.GetComponent<ClearStreakDecay>() == null)
            feel.gameObject.AddComponent<ClearStreakDecay>();
    }

    void Awake() => _feel = GetComponent<FeelFeedback>();

    void Update()
    {
        if (_feel == null) _feel = FeelFeedback.Instance;
        if (_feel == null) return;

        int clear = _feel.ClearComboStep;
        if (clear > 0)
        {
            _lastClear = clear;
            _armedUntil = _feel.ClearExpiresAt;
            _decayFired = false;
            return;
        }

        if (_decayFired || _lastClear < 1) return;
        if (_armedUntil < 0f || Time.unscaledTime < _armedUntil) return;

        _decayFired = true;
        _lastClear = 0;
        if (_feel.sfxEnabled && AudioManager.Instance != null)
            AudioManager.Instance.PlaySoftWhooshDeep();
        if (_feel.vfxEnabled)
            CelestialVFXManager.Ensure()?.PlaySoftSpark(transform.position);
    }
}
