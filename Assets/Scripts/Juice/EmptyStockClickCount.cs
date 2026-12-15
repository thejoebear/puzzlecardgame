using UnityEngine;

/// <summary>
/// Soft UI click under empty-stock grit on first tap only — mid-play telegraph.
/// </summary>
public static class EmptyStockClickCount
{
    public static void OnGrit(int streak)
    {
        // EmptyStockGrit owns the reject SFX — no stacked UI click (clarity pass).
    }
}
