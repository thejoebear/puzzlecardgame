using UnityEngine;

/// <summary>
/// Extra descending cascade ticks while stock recycles a deep waste —
/// complements StockRecycle depth whoosh. Mid-play only.
/// </summary>
public class RecycleWhooshDepth : MonoBehaviour
{
    public static RecycleWhooshDepth Ensure()
    {
        var host = FeelFeedback.Ensure();
        if (host == null) return null;
        var existing = host.GetComponent<RecycleWhooshDepth>();
        if (existing != null) return existing;
        return host.gameObject.AddComponent<RecycleWhooshDepth>();
    }

    public void Play(int wasteCount, Vector3 worldPos)
    {
        if (wasteCount < 4) return;
        StartCoroutine(Routine(wasteCount, worldPos));
    }

    private System.Collections.IEnumerator Routine(int wasteCount, Vector3 worldPos)
    {
        // One depth accent tick + spark trail — StockRecycle owns unlock/flick.
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayCascadeTick(Mathf.Clamp(wasteCount / 4, 1, 4));
        int sparks = Mathf.Min(wasteCount / 3, 3);
        for (int i = 0; i < sparks; i++)
        {
            CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + Vector3.up * (10f * i));
            yield return new WaitForSecondsRealtime(0.05f);
        }
    }
}
