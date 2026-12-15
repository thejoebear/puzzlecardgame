using UnityEngine;

/// <summary>
/// Soft deep whoosh when foundation combo window expires — mid-play exhale.
/// </summary>
public static class ComboDecayWhoosh
{
    public static void Play()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySoftWhooshDeep();
    }
}
