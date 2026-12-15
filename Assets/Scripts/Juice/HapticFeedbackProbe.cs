using UnityEngine;

/// <summary>
/// Editor/dev helper: logs when coarse haptics would fire (no vibrate in Editor).
/// Enable via PlayerPrefs HapticsDebug=1. Mid-play feedback only — not celebration copy.
/// </summary>
public class HapticFeedbackProbe : MonoBehaviour
{
    private static bool _hooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (PlayerPrefs.GetInt("HapticsDebug", 0) == 0) return;
        if (_hooked) return;
        _hooked = true;
        var host = FeelFeedback.Ensure();
        if (host != null && host.GetComponent<HapticFeedbackProbe>() == null)
            host.gameObject.AddComponent<HapticFeedbackProbe>();
    }

    void Update()
    {
        // Probe is a no-op marker so FeelFeedback.Update + MobileHaptics.Tick stay the source of truth.
        // Keeping this component lets us grep/runtime-toggle haptic debug without touching celebration UX.
    }
}
