using UnityEngine;

/// <summary>
/// Soft spark when waste pile grows past a few cards — depth telegraph.
/// </summary>
public class WasteDepthSpark : MonoBehaviour
{
    private SolitaireManager _manager;
    private int _lastWaste = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var mgr = Object.FindFirstObjectByType<SolitaireManager>();
        if (mgr != null && mgr.GetComponent<WasteDepthSpark>() == null)
            mgr.gameObject.AddComponent<WasteDepthSpark>();
    }

    void LateUpdate()
    {
        if (_manager == null) _manager = FindFirstObjectByType<SolitaireManager>();
        if (_manager == null || _manager.waste == null) return;

        int count = _manager.waste.Count;
        if (count == _lastWaste) return;
        int prev = _lastWaste;
        _lastWaste = count;

        // Milestone sparks at 5 / 10 / 15 — not every draw.
        if (count <= prev) return;
        if (count != 5 && count != 10 && count != 15) return;
        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;

        Vector3 pos = _manager.wastePile != null ? _manager.wastePile.position : transform.position;
        CelestialVFXManager.Ensure()?.PlaySoftSpark(pos);
        if (count >= 10) ComboRingVfx.Ensure()?.Pulse(pos, 1);
    }
}
