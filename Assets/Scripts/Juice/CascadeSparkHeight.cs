using UnityEngine;

/// <summary>
/// Raises cascade spark height with step — mid-play visual ladder.
/// </summary>
public static class CascadeSparkHeight
{
    public static Vector3 Offset(Vector3 worldPos, int step)
    {
        float sway = Mathf.Sin(step * 1.7f) * (8f + step * 1.5f);
        return worldPos + Vector3.up * (6f + step * 9f) + Vector3.right * sway;
    }
}
