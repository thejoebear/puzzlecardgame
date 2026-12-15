using UnityEngine;

/// <summary>
/// Soft fan sparks when lifting a tall stack — mid-play only.
/// </summary>
public static class DragLiftStackFan
{
    public static void Play(Vector3 worldPos, int stackSize)
    {
        if (stackSize < 3) return;
        int n = Mathf.Min(stackSize - 1, 4);
        for (int i = 0; i < n; i++)
        {
            float ang = (i / (float)n) * Mathf.PI;
            Vector3 offset = new Vector3(Mathf.Cos(ang) * 18f, Mathf.Sin(ang) * 14f, 0f);
            CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos + offset);
        }
    }
}
