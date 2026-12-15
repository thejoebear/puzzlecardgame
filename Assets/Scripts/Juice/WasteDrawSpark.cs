using UnityEngine;

/// <summary>
/// Soft spark on waste pile when drawing — mid-play waste presence.
/// </summary>
public static class WasteDrawSpark
{
    public static void Play(Vector3 wastePos)
    {
        CelestialVFXManager.Ensure()?.PlaySoftSpark(wastePos);
        CelestialVFXManager.Ensure()?.PlaySoftSpark(wastePos + Vector3.down * 10f);
    }
}
