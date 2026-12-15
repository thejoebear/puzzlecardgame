using UnityEngine;

/// <summary>
/// Soft cue on the first successful land after a deal — mid-play board engagement.
/// </summary>
public class FirstMoveOfDeal : MonoBehaviour
{
    private bool _armed = true;
    private bool _fired;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var host = FeelFeedback.Ensure();
        if (host != null && host.GetComponent<FirstMoveOfDeal>() == null)
            host.gameObject.AddComponent<FirstMoveOfDeal>();
    }

    public void NoteDealBegan()
    {
        _armed = true;
        _fired = false;
    }

    public void NoteLand(Vector3 worldPos)
    {
        if (!_armed || _fired) return;
        _fired = true;
        _armed = false;
        // Visual engage only — CardLand owns the land SFX beat.
        CelestialVFXManager.Ensure()?.PlayRevealShimmer(worldPos);
        ComboRingVfx.Ensure()?.Pulse(worldPos, 1);
    }

    public static FirstMoveOfDeal Ensure()
    {
        var host = FeelFeedback.Ensure();
        if (host == null) return null;
        var existing = host.GetComponent<FirstMoveOfDeal>();
        if (existing != null) return existing;
        return host.gameObject.AddComponent<FirstMoveOfDeal>();
    }
}
