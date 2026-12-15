using UnityEngine;

/// <summary>
/// Extra grit layer on locked-pile reject — mid-play only.
/// </summary>
public static class LockedRejectGrit
{
    public static void Play(Vector3 worldPos)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayEmptyStockGrit();
        EmptyStockGritVfx.Burst(worldPos);
    }
}
