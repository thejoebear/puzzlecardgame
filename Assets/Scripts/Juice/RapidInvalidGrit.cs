using UnityEngine;

/// <summary>
/// Escalating grit when the player spam-invalids mid-play — sensory brake, no copy.
/// </summary>
public class RapidInvalidGrit : MonoBehaviour
{
    public static RapidInvalidGrit Ensure()
    {
        var host = FeelFeedback.Ensure();
        if (host == null) return null;
        var existing = host.GetComponent<RapidInvalidGrit>();
        if (existing != null) return existing;
        return host.gameObject.AddComponent<RapidInvalidGrit>();
    }

    private int _streak;
    private float _lastAt = -999f;

    public void Register(Vector3 worldPos)
    {
        if (Time.unscaledTime - _lastAt <= 0.7f)
            _streak = Mathf.Min(_streak + 1, 5);
        else
            _streak = 0;
        _lastAt = Time.unscaledTime;

        // Visual escalate only — InvalidMove owns the reject SFX beat.
        if (_streak < 2) return;
        if (_streak >= 3)
            EmptyStockGritVfx.Burst(worldPos);
        if (_streak >= 4 && ScreenShake.Instance != null)
            ScreenShake.Instance.Shake(0.12f, 0.12f);
    }

    public void Reset()
    {
        _streak = 0;
        _lastAt = -999f;
    }
}
