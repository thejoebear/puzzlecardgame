using UnityEngine;

/// <summary>
/// Optional tactile feedback. Intentionally conservative until a Core Haptics plugin ships —
/// Apple review dislikes spammy Handheld.Vibrate on every card flick.
/// </summary>
public static class MobileHaptics
{
    public static void Light()
    {
        // Reserved for a future Core Haptics / UIImpactFeedbackStyleLight binding.
    }

    public static void WinCelebration()
    {
#if UNITY_IOS && !UNITY_EDITOR
        // Single buzz on victory only.
        Handheld.Vibrate();
#endif
    }
}
