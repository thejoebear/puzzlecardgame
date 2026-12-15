using UnityEngine;

/// <summary>
/// Stack-aware cancel haptics — soft for singles, medium ladder for tall stacks.
/// </summary>
public static class DragCancelHapticDepth
{
    public static void Play(int stackSize)
    {
        if (stackSize >= 5)
        {
            MobileHaptics.RapidTap(3);
            return;
        }
        if (stackSize >= 3)
        {
            MobileHaptics.Medium();
            return;
        }
        MobileHaptics.Light();
    }
}
