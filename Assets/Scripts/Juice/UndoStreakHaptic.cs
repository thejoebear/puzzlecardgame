using UnityEngine;

/// <summary>
/// Escalating haptic for rapid undo streaks — mid-play rewind feel.
/// </summary>
public static class UndoStreakHaptic
{
    public static void Play(int streak)
    {
        if (streak < 2)
        {
            MobileHaptics.Light();
            return;
        }
        MobileHaptics.RapidTap(Mathf.Min(streak, 5));
    }
}
