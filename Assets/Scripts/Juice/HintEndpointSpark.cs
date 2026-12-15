using UnityEngine;

/// <summary>
/// Soft sparks at both ends of a hint path — mid-play telegraph.
/// </summary>
public static class HintEndpointSpark
{
    public static void Play(Vector3 from, Vector3 to)
    {
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        vfx.PlaySoftSpark(from);
        vfx.PlaySoftSpark(to);
        vfx.PlaySoftSpark(Vector3.Lerp(from, to, 0.5f));
    }
}
