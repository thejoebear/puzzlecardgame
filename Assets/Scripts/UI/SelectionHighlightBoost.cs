using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Under High Contrast, thicken the EventSystem selection outline feel by scaling
/// the currently selected selectable slightly and restoring on change.
/// </summary>
public class SelectionHighlightBoost : MonoBehaviour
{
    private GameObject lastSelected;
    private Vector3 lastBaseScale = Vector3.one;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Object.FindFirstObjectByType<SelectionHighlightBoost>() != null) return;
        var go = new GameObject(nameof(SelectionHighlightBoost));
        DontDestroyOnLoad(go);
        go.AddComponent<SelectionHighlightBoost>();
    }

    void LateUpdate()
    {
        if (EventSystem.current == null) return;
        GameObject sel = EventSystem.current.currentSelectedGameObject;

        if (sel == lastSelected) return;

        // Restore previous.
        if (lastSelected != null)
        {
            lastSelected.transform.localScale = lastBaseScale;
        }

        lastSelected = sel;
        if (sel == null) return;

        lastBaseScale = sel.transform.localScale;
        if (AccessibilitySettings.HighContrast || AccessibilitySettings.TextScale > 1.05f)
        {
            float bump = AccessibilitySettings.HighContrast ? 1.08f : 1.04f;
            sel.transform.localScale = lastBaseScale * bump;
        }
    }
}
