using UnityEngine;

/// <summary>
/// Soft whoosh every 12th dealt card — mid-play deal rhythm accent.
/// </summary>
public static class DealStaggerWhoosh
{
    public static void OnDeal(int dealIndex)
    {
        if (dealIndex <= 0 || dealIndex % 12 != 0) return;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySoftWhooshBright();
    }

    public static void OnDeal(int dealIndex, Vector3 worldPos)
    {
        OnDeal(dealIndex);
        DealStaggerSpark.MaybePlay(dealIndex, worldPos);
    }
}
