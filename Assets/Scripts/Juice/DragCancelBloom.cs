using UnityEngine;

/// <summary>
/// Soft bloom dip on tall drag-cancel — mid-play reject weight.
/// </summary>
public static class DragCancelBloom
{
    public static void MaybePlay(int stackSize)
    {
        if (stackSize < 4) return;
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.08f + stackSize * 0.02f, 0.18f);
    }
}
