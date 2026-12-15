using UnityEngine;

/// <summary>
/// Soft capacity-style thud when landing a tall stack on tableau — mid-play only.
/// </summary>
public static class StackLandThud
{
    public static void MaybePlay(int stackSize, Vector3 worldPos)
    {
        if (stackSize < 3) return;
        // Extra weight only for very tall stacks — CardLand snap already played.
        if (stackSize < 5) return;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayCapacityThunk();
        ComboRingVfx.Ensure()?.Pulse(worldPos, 2);
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + Vector3.down * 10f);
        MobileHaptics.Medium();
    }
}
