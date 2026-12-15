using UnityEngine;

/// <summary>
/// Soft combo-ring pulse on tall drag-cancel stacks — mid-play settle cue.
/// </summary>
public static class DragCancelRingPulse
{
    public static void MaybePlay(Vector3 worldPos, int stackSize)
    {
        if (stackSize < 3) return;
        ComboRingVfx.Ensure()?.Pulse(worldPos, stackSize >= 5 ? 2 : 1);
    }
}
