using UnityEngine;

/// <summary>
/// Tiny spark when constellation link lines draw — visual amp only.
/// Hooks via static call from link manager if present.
/// </summary>
public static class ConstellationLinkJuice
{
    public static void OnLinkDrawn(Vector3 a, Vector3 b)
    {
        Vector3 mid = (a + b) * 0.5f;
        CelestialVFXManager.Ensure()?.PlaySoftSpark(mid);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUiClick();
    }
}
