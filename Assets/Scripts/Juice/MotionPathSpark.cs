using UnityEngine;

/// <summary>
/// Soft mid-flight sparks while CardMotion is moving — attaches at runtime.
/// </summary>
public class MotionPathSpark : MonoBehaviour
{
    private float _nextAt;
    private CardMotion _motion;

    void Awake()
    {
        _motion = GetComponent<CardMotion>();
    }

    void Update()
    {
        if (_motion == null || !_motion.IsMoving) return;
        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + 0.07f;
        CelestialVFXManager.Ensure()?.EmitDragTrail(transform.position);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        // Existing cards pick this up via CardMotion.Awake hook below if present;
        // also patch any live CardMotion instances.
        foreach (var motion in Object.FindObjectsByType<CardMotion>(FindObjectsSortMode.None))
        {
            if (motion.GetComponent<MotionPathSpark>() == null)
                motion.gameObject.AddComponent<MotionPathSpark>();
        }
    }
}
