using UnityEngine;

/// <summary>
/// Extra soft sparks along an active starlight hint path — mid-play telegraph.
/// </summary>
public class HintPathSparkle : MonoBehaviour
{
    private float _nextAt;
    private Vector3 _from;
    private Vector3 _to;
    private float _until = -1f;

    public static HintPathSparkle Ensure()
    {
        var host = FeelFeedback.Ensure();
        if (host == null) return null;
        var existing = host.GetComponent<HintPathSparkle>();
        if (existing != null) return existing;
        return host.gameObject.AddComponent<HintPathSparkle>();
    }

    public void Arm(Vector3 from, Vector3 to, float seconds = 1.6f)
    {
        _from = from;
        _to = to;
        _until = Time.unscaledTime + seconds;
        _nextAt = Time.unscaledTime;
    }

    void Update()
    {
        if (Time.unscaledTime > _until) return;
        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.22f;
        float t = Random.Range(0.15f, 0.85f);
        CelestialVFXManager.Ensure()?.PlaySoftSpark(Vector3.Lerp(_from, _to, t));
    }
}
