using UnityEngine;

/// <summary>
/// Pitch-ish depth via extra capacity thunks for very tall cancel stacks.
/// Mid-play only.
/// </summary>
public static class DragCancelThudDepth
{
    public static void MaybePlay(int stackSize)
    {
        if (stackSize < 5) return;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayCapacityThunk();
    }
}
