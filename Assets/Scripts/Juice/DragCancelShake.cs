using UnityEngine;

/// <summary>
/// Soft screen shake on tall drag-cancel — mid-play reject weight.
/// </summary>
public static class DragCancelShake
{
    public static void MaybePlay(int stackSize)
    {
        if (stackSize < 4) return;
        if (ScreenShake.Instance != null)
            ScreenShake.Instance.Shake(0.08f + stackSize * 0.01f, 0.08f);
    }
}
