using UnityEngine;

/// <summary>
/// Escalates empty-stock grit intensity on repeated dead-clicks — mid-play brake.
/// </summary>
public class EmptyStockGritEscalate : MonoBehaviour
{
    public static EmptyStockGritEscalate Ensure()
    {
        var host = FeelFeedback.Ensure();
        if (host == null) return null;
        var existing = host.GetComponent<EmptyStockGritEscalate>();
        if (existing != null) return existing;
        return host.gameObject.AddComponent<EmptyStockGritEscalate>();
    }

    private int _streak;
    private float _lastAt = -999f;

    public int LastStreak => _streak;

    public int Register()
    {
        if (Time.unscaledTime - _lastAt <= 0.8f)
            _streak = Mathf.Min(_streak + 1, 5);
        else
            _streak = 0;
        _lastAt = Time.unscaledTime;
        return _streak;
    }

    public void Reset()
    {
        _streak = 0;
        _lastAt = -999f;
    }
}
