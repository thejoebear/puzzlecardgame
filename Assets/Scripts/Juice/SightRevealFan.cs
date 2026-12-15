using System.Collections;
using UnityEngine;

/// <summary>
/// Soft fan of sparks across mystery reveals for Astral Sight — mid-play only.
/// </summary>
public class SightRevealFan : MonoBehaviour
{
    public static SightRevealFan Ensure()
    {
        var host = FeelFeedback.Ensure();
        if (host == null) return null;
        var existing = host.GetComponent<SightRevealFan>();
        if (existing != null) return existing;
        return host.gameObject.AddComponent<SightRevealFan>();
    }

    public void Play(Vector3[] positions)
    {
        if (positions == null || positions.Length == 0) return;
        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        StartCoroutine(Routine(positions));
    }

    private IEnumerator Routine(Vector3[] positions)
    {
        for (int i = 0; i < positions.Length; i++)
        {
            CelestialVFXManager.Ensure()?.PlayRevealShimmer(positions[i]);
            yield return new WaitForSecondsRealtime(0.06f);
        }
    }
}
