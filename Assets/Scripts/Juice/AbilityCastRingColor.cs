using UnityEngine;

/// <summary>
/// Ability-flavored ring pulses — Sight soft (2), Pull medium (2+trail), Nebula heavy (3).
/// Mid-play only; complements AbilityWhooshTail.
/// </summary>
public static class AbilityCastRingColor
{
    public static void Sight(Vector3 worldPos)
    {
        ComboRingVfx.Ensure()?.Pulse(worldPos, 2);
        ComboRingVfx.Ensure()?.Pulse(worldPos + Vector3.up * 8f, 1);
    }

    public static void Pull(Vector3 worldPos)
    {
        ComboRingVfx.Ensure()?.Pulse(worldPos, 2);
        CelestialVFXManager.Ensure()?.EmitDragTrail(worldPos);
    }

    public static void Nebula(Vector3 worldPos)
    {
        ComboRingVfx.Ensure()?.Pulse(worldPos, 3);
        ComboRingVfx.Ensure()?.Pulse(worldPos + Vector3.up * 16f, 2);
    }
}
