using UnityEngine;

/// <summary>
/// Soft sensory nudge when a tableau column is one card under capacity after a land.
/// Does not change rules — reads capacity only.
/// </summary>
public static class TableauCapacityNudge
{
    public static void AfterTableauLand(SolitaireManager manager, int tableauIndex, Vector3 worldPos)
    {
        if (manager == null) return;
        if (manager.activeTableauCapacity <= 0) return;
        if (tableauIndex < 0 || tableauIndex >= manager.tableaus.Length) return;

        int count = manager.tableaus[tableauIndex].Count;
        int cap = manager.activeTableauCapacity;
        if (count != cap - 1 && count != cap) return;

        // Exact-full owns the capacity thunk beat; near-full is visual telegraph only.
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
        if (count >= cap)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCapacityThunk();
            ComboRingVfx.Ensure()?.Pulse(worldPos, 1);
            MobileHaptics.SoftSuccess();
        }
    }
}
