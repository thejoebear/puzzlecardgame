using UnityEngine;

/// <summary>
/// Soft UI tick when drag-near-target fires — mid-play lock-on audio.
/// Rate-limited inside FeelFeedback.DragNearTarget.
/// </summary>
public static class DragNearTick
{
    public static void Play()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUiClick();
    }
}
