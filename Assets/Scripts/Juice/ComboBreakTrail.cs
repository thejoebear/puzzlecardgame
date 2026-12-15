using UnityEngine;

/// <summary>
/// Brief error-puff trail when a foundation combo breaks on invalid — mid-play only.
/// </summary>
public static class ComboBreakTrail
{
    public static void Play(Vector3 worldPos, int brokenStep)
    {
        if (brokenStep < 1) return;
        var vfx = CelestialVFXManager.Ensure();
        if (vfx == null) return;
        vfx.PlayErrorPuff(worldPos);
        for (int i = 1; i <= Mathf.Min(brokenStep, 3); i++)
            vfx.PlaySoftSpark(worldPos + Vector3.up * (12f * i) + Vector3.right * (i % 2 == 0 ? 10f : -10f));
    }
}
