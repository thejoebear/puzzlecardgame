using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// While a drag is active, softly re-spark currently highlighted piles.
/// Mid-play telegraph only — no celebration copy (PR #9).
/// </summary>
public class ValidTargetPulse : MonoBehaviour
{
    public static ValidTargetPulse Instance { get; private set; }

    public float interval = 0.85f;
    private float _nextAt;
    private bool _active;
    private readonly List<Transform> _targets = new List<Transform>(8);

    public static ValidTargetPulse Ensure()
    {
        if (Instance != null) return Instance;
        var host = FeelFeedback.Ensure();
        if (host == null) return null;
        Instance = host.GetComponent<ValidTargetPulse>();
        if (Instance == null) Instance = host.gameObject.AddComponent<ValidTargetPulse>();
        return Instance;
    }

    public void Begin(IEnumerable<Transform> targets)
    {
        _targets.Clear();
        if (targets != null)
        {
            foreach (var t in targets)
            {
                if (t != null) _targets.Add(t);
            }
        }
        _active = _targets.Count > 0;
        _nextAt = Time.unscaledTime + interval;
    }

    public void End()
    {
        _active = false;
        _targets.Clear();
    }

    void Update()
    {
        if (!_active) return;
        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + interval;

        for (int i = 0; i < _targets.Count; i++)
        {
            var t = _targets[i];
            if (t == null) continue;
            CelestialVFXManager.Ensure()?.PlaySoftSpark(t.position);
        }
    }
}
