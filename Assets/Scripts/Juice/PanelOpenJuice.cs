using UnityEngine;

/// <summary>
/// Sensory-only panel open — UI click + soft spark. No celebration copy.
/// Fences Victory / GameOver / Celebration names so PR #9 owns those panels.
/// </summary>
public class PanelOpenJuice : MonoBehaviour
{
    public bool playOnEnable = true;
    public bool sparkle = true;

    void OnEnable()
    {
        if (!playOnEnable || !Application.isPlaying) return;
        // Fence vs PR #9 — skip victory/game-over celebration panels entirely.
        string n = gameObject.name;
        if (n.IndexOf("Victory", System.StringComparison.OrdinalIgnoreCase) >= 0) return;
        if (n.IndexOf("GameOver", System.StringComparison.OrdinalIgnoreCase) >= 0) return;
        if (n.IndexOf("Celebration", System.StringComparison.OrdinalIgnoreCase) >= 0) return;
        FeelFeedback.Ensure()?.UiClick();
        if (sparkle) CelestialVFXManager.Ensure()?.PlaySoftSpark(transform.position);
    }
}
