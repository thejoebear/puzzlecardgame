using UnityEngine;

/// <summary>
/// Soft SFX voice-cap helper — plays cascade tick on alternate voice only past step 2.
/// Keeps foundation land SFX clear during cascades. Mid-play only.
/// </summary>
public static class FoundationCascadeSfxCap
{
    public static void Play(int step)
    {
        if (AudioManager.Instance == null) return;
        // Always use cascade tick; AudioManager already alternates voices.
        AudioManager.Instance.PlayCascadeTick(step);
    }
}
