using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Explicit navigation for Settings accessibility toggles / sliders
/// so gamepad / keyboard can walk Reduced Motion → Contrast → Haptics → Text Size.
/// </summary>
public class SettingsFocusOrder : MonoBehaviour
{
    void OnEnable()
    {
        Apply();
    }

    public void Apply()
    {
        var selectables = new List<Selectable>();
        Collect(transform, "MusicSlider", selectables);
        Collect(transform, "SFXSlider", selectables);
        Collect(transform, "BatterySaverToggle", selectables);
        Collect(transform, "ReducedMotionToggle", selectables);
        Collect(transform, "HighContrastToggle", selectables);
        Collect(transform, "HapticsToggle", selectables);
        Collect(transform, "TextScaleButton", selectables);
        Collect(transform, "HowToPlayButton", selectables);
        Collect(transform, "ResetProgressButton", selectables);
        Collect(transform, "BackButton", selectables);

        for (int i = 0; i < selectables.Count; i++)
        {
            Selectable cur = selectables[i];
            if (cur == null) continue;
            Navigation nav = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? selectables[i - 1] : selectables[selectables.Count - 1],
                selectOnDown = i < selectables.Count - 1 ? selectables[i + 1] : selectables[0],
                selectOnLeft = cur.navigation.selectOnLeft,
                selectOnRight = cur.navigation.selectOnRight
            };
            cur.navigation = nav;
        }

        if (selectables.Count > 0 && EventSystem.current != null
            && (EventSystem.current.currentSelectedGameObject == null
                || !EventSystem.current.currentSelectedGameObject.transform.IsChildOf(transform)))
        {
            EventSystem.current.SetSelectedGameObject(selectables[0].gameObject);
        }
    }

    private static void Collect(Transform root, string name, List<Selectable> list)
    {
        Transform t = FindDeep(root, name);
        if (t == null) return;
        Selectable s = t.GetComponent<Selectable>();
        if (s != null && !list.Contains(s)) list.Add(s);
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }
}
