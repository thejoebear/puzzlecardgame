using UnityEngine;

/// <summary>
/// Soft reverse fan when cancelling a tall drag — mid-play reject feel.
/// </summary>
public static class DragCancelStackFan
{
    public static void Play(Vector3 worldPos, int stackSize)
    {
        if (stackSize < 3) return;
        DragCancelFanWhoosh.MaybePlay(stackSize);
        int n = Mathf.Min(stackSize - 1, 4);
        for (int i = 0; i < n; i++)
        {
            float ang = Mathf.PI + (i / (float)n) * Mathf.PI;
            Vector3 offset = new Vector3(Mathf.Cos(ang) * 16f, Mathf.Sin(ang) * 12f, 0f);
            CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + offset);
        }
    }
}
