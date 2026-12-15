using UnityEngine;

/// <summary>
/// Boots FeelFeedback early so first deal/flick already has a coordinator.
/// Safe no-op if scene already contains one.
/// </summary>
public static class JuiceBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        FeelFeedback.Ensure();
        if (AudioManager.Instance == null)
            Object.FindFirstObjectByType<AudioManager>();
        CelestialVFXManager.Ensure();
        IdleHintPulse.Ensure();
    }
}
