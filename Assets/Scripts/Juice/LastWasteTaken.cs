using UnityEngine;

/// <summary>
/// Soft tick when the last waste card is taken — empty-waste telegraph.
/// Mid-play only — no celebration copy (PR #9).
/// </summary>
public class LastWasteTaken : MonoBehaviour
{
    private SolitaireManager _manager;
    private int _lastWaste = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var mgr = Object.FindFirstObjectByType<SolitaireManager>();
        if (mgr != null && mgr.GetComponent<LastWasteTaken>() == null)
            mgr.gameObject.AddComponent<LastWasteTaken>();
    }

    void LateUpdate()
    {
        if (_manager == null) _manager = FindFirstObjectByType<SolitaireManager>();
        if (_manager == null || _manager.waste == null) return;

        int count = _manager.waste.Count;
        if (_lastWaste > 0 && count == 0)
        {
            Vector3 pos = _manager.wastePile != null ? _manager.wastePile.position : transform.position;
            if (FeelFeedback.Instance == null || FeelFeedback.Instance.sfxEnabled)
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayCascadeTick(1);
            }
            if (FeelFeedback.Instance == null || FeelFeedback.Instance.vfxEnabled)
            {
                CelestialVFXManager.Ensure()?.PlaySoftSpark(pos);
                CelestialVFXManager.Ensure()?.PlayRevealShimmer(pos);
            }
            MobileHaptics.Light();
        }
        _lastWaste = count;
    }
}
