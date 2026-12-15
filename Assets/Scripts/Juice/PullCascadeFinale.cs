using UnityEngine;

/// <summary>
/// Soft finale when gravity pull moves 3+ cards — visual/haptic only.
/// AbilityCastPull owns cast SFX; CardLand owns each foundation land beat.
/// </summary>
public static class PullCascadeFinale
{
    public static void MaybePlay(int cascadeCount, Vector3 worldPos)
    {
        if (cascadeCount < 3) return;
        CelestialVFXManager.Ensure()?.PlayStarIgnite(worldPos);
        ComboRingVfx.Ensure()?.Pulse(worldPos, Mathf.Min(cascadeCount - 1, 4));
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.4f + cascadeCount * 0.05f, 0.35f);
        MobileHaptics.RapidTap(cascadeCount);
    }
}
