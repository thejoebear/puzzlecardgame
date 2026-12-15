using System.Collections;
using UnityEngine;

/// <summary>
/// Staggers soft sparks along a cascade path for gravity-pull multi-lands.
/// Mid-play VFX only — no celebration copy (PR #9).
/// </summary>
public class CascadeStaggerSpark : MonoBehaviour
{
    public static CascadeStaggerSpark Ensure()
    {
        var host = FeelFeedback.Ensure();
        if (host == null) return null;
        var existing = host.GetComponent<CascadeStaggerSpark>();
        if (existing != null) return existing;
        return host.gameObject.AddComponent<CascadeStaggerSpark>();
    }

    public void Play(Vector3 from, Vector3 to, int count)
    {
        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        count = Mathf.Clamp(count, 2, 6);
        StartCoroutine(Routine(from, to, count));
    }

    private IEnumerator Routine(Vector3 from, Vector3 to, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float t = (i + 1) / (float)(count + 1);
            CelestialVFXManager.Ensure()?.PlaySoftSpark(Vector3.Lerp(from, to, t));
            yield return new WaitForSecondsRealtime(0.045f);
        }
    }
}
