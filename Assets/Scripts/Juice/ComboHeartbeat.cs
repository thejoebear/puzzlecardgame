using UnityEngine;

/// <summary>
/// Soft post bloom pulse while a foundation combo window is open — mid-play only.
/// </summary>
public class ComboHeartbeat : MonoBehaviour
{
    public float interval = 0.85f;
    private float _nextAt;
    private FeelFeedback _feel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var feel = FeelFeedback.Ensure();
        if (feel != null && feel.GetComponent<ComboHeartbeat>() == null)
            feel.gameObject.AddComponent<ComboHeartbeat>();
    }

    void Update()
    {
        if (_feel == null) _feel = FeelFeedback.Instance;
        if (_feel == null || !_feel.postEnabled) return;
        if (_feel.FoundationComboStep < 1) return;
        if (Time.unscaledTime > _feel.ComboExpiresAt) return;
        if (Time.unscaledTime < _nextAt) return;
        _nextAt = Time.unscaledTime + interval;

        // Bloom pulse only — cascade/land own combo SFX (clarity pass).
        float bloom = 1.05f + _feel.FoundationComboStep * 0.08f;
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(bloom, 0.2f);
    }
}
