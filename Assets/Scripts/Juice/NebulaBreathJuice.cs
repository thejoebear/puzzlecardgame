using UnityEngine;

/// <summary>
/// Soft ambient sparks while Nebula is active — mid-play sensory only.
/// </summary>
public class NebulaBreathJuice : MonoBehaviour
{
    public float interval = 1.6f;
    private float _nextAt;
    private AbilitySystem _abilities;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var host = FeelFeedback.Ensure();
        if (host != null && host.GetComponent<NebulaBreathJuice>() == null)
            host.gameObject.AddComponent<NebulaBreathJuice>();
    }

    void Update()
    {
        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (_abilities == null) _abilities = FindFirstObjectByType<AbilitySystem>();
        if (_abilities == null || !_abilities.isNebulaActive) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + interval + Random.Range(0f, 0.4f);

        var mgr = FindFirstObjectByType<SolitaireManager>();
        Vector3 pos = mgr != null && mgr.stockPile != null
            ? mgr.stockPile.position + Vector3.up * Random.Range(-20f, 40f) + Vector3.right * Random.Range(-60f, 60f)
            : transform.position;
        CelestialVFXManager.Ensure()?.PlaySoftSpark(pos);
    }
}
