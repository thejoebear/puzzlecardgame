using UnityEngine;

/// <summary>
/// Densifies auto-move trails during gravity pull cascades — mid-play only.
/// </summary>
public static class PullTrailDensity
{
    public static void Play(Vector3 from, Vector3 to, int cascadeIndex)
    {
        int steps = Mathf.Clamp(2 + cascadeIndex, 2, 6);
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            CelestialVFXManager.Ensure()?.EmitDragTrail(Vector3.Lerp(from, to, t));
        }
    }
}
