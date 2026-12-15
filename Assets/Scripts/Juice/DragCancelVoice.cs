using UnityEngine;

/// <summary>
/// Soft thud voice by stack size — single=deep whoosh only layer, tall=thunk already.
/// Complements DragCancelSoftWhoosh / DragCancelThudDepth.
/// </summary>
public static class DragCancelVoice
{
    public static void MaybePlay(int stackSize)
    {
        // DragCancelThud owns the reject beat (clarity pass).
    }
}
