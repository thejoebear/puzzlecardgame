using UnityEngine;

/// <summary>
/// Soft whoosh under drag-cancel thud for small stacks — soft settle, not grit.
/// Tall stacks keep the capacity thunk via DragCancelThudDepth.
/// </summary>
public static class DragCancelSoftWhoosh
{
    public static void MaybePlay(int stackSize)
    {
        // DragCancelThud owns the reject beat — no stacked whoosh (clarity pass).
    }
}
