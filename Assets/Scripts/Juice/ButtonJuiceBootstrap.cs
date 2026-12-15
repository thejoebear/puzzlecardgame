using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ensures primary UI buttons get UIButtonJuice so clicks feel tactile without prefab edits.
/// </summary>
public static class ButtonJuiceBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        foreach (var button in Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (button == null) continue;
            if (button.GetComponent<UIButtonJuice>() == null)
                button.gameObject.AddComponent<UIButtonJuice>();
        }
    }
}
