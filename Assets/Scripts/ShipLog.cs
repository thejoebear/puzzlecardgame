using UnityEngine;

/// <summary>
/// Verbose logging gated for release App Store builds.
/// Errors/warnings still go through Unity so real failures remain visible.
/// </summary>
public static class ShipLog
{
    public static bool VerboseEnabled
    {
        get
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return true;
#else
            return false;
#endif
        }
    }

    public static void Info(string message)
    {
        if (VerboseEnabled) Debug.Log(message);
    }

    public static void Warn(string message)
    {
        Debug.LogWarning(message);
    }

    public static void Error(string message)
    {
        Debug.LogError(message);
    }
}
