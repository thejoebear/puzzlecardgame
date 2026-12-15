using UnityEngine;
using System.Collections;

/// <summary>
/// Soft opening chime when a deal begins — sets the celestial mood without delaying play.
/// </summary>
public class DealFanfare : MonoBehaviour
{
    public static void Play()
    {
        var host = FeelFeedback.Ensure();
        if (host == null) return;
        host.StartCoroutine(Routine());
    }

    private static IEnumerator Routine()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayDealFlourish();
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.0f, 0.5f);
        CelestialVFXManager.Ensure()?.PlayRevealShimmer(Vector3.zero);
        yield return null;
    }
}
