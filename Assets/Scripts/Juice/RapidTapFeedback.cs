using UnityEngine;

/// <summary>
/// Soft pitch ladder for rapid successful lands (any pile) within a short window.
/// Mid-play feedback only — does not touch celebration panel copy (PR #9).
/// </summary>
public class RapidTapFeedback : MonoBehaviour
{
    public static RapidTapFeedback Instance { get; private set; }

    public float windowSeconds = 1.1f;
    public int maxStep = 6;

    private int _step;
    private float _lastAt = -999f;

    public static RapidTapFeedback Ensure()
    {
        if (Instance != null) return Instance;
        var host = FeelFeedback.Ensure();
        if (host == null) return null;
        Instance = host.GetComponent<RapidTapFeedback>();
        if (Instance == null) Instance = host.gameObject.AddComponent<RapidTapFeedback>();
        return Instance;
    }

    public void RegisterSuccess(Vector3 worldPos)
    {
        if (Time.unscaledTime - _lastAt <= windowSeconds)
            _step = Mathf.Min(_step + 1, maxStep);
        else
            _step = 0;
        _lastAt = Time.unscaledTime;

        // Visual/haptic ladder only — CardLand snap owns the land SFX beat.
        if (_step < 2) return;
        if (_step >= 3)
            ComboRingVfx.Ensure()?.Pulse(worldPos, Mathf.Min(_step - 1, 3));
        if (_step >= 4 && CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.15f + (_step - 4) * 0.08f, 0.22f);
        if (_step >= 2)
            MobileHaptics.RapidTap(_step);
    }

    public void Reset()
    {
        _step = 0;
        _lastAt = -999f;
    }
}
