using UnityEngine;

/// <summary>Legacy — CategoryClear owns the clear beat (clarity pass).</summary>
public static class CategoryClearWhoosh
{
    public static void Play(bool isFinalClear)
    {
        // Final clear still gets a soft flourish accent (no whoosh).
        if (isFinalClear && AudioManager.Instance != null)
            AudioManager.Instance.PlayDealFlourish();
    }
}
