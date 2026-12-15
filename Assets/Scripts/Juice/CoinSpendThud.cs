using UnityEngine;

/// <summary>
/// Soft thud layered on coin spend — mid-play economy sensory (not celebration copy).
/// </summary>
public static class CoinSpendThud
{
    public static void Play(Vector3 worldPos, int amount)
    {
        if (amount <= 0) return;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayDragCancelThud();
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
    }
}
