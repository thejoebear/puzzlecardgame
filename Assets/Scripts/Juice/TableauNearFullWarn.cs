using UnityEngine;

/// <summary>
/// Soft warn spark when a tableau is 2-under capacity after land — early telegraph.
/// Complements TableauCapacityNudge (1-under / full). Mid-play only.
/// </summary>
public static class TableauNearFullWarn
{
    public static void AfterTableauLand(SolitaireManager manager, int tableauIndex, Vector3 worldPos)
    {
        if (manager == null || manager.activeTableauCapacity <= 0) return;
        if (tableauIndex < 0 || tableauIndex >= manager.tableaus.Length) return;

        int count = manager.tableaus[tableauIndex].Count;
        int cap = manager.activeTableauCapacity;
        if (count != cap - 2) return;

        // Visual only — CardLand owns the land SFX; capacity nudge owns full thunk.
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
    }
}
