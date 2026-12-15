using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Explicit up/down focus for the in-run pause menu (Resume → Restart → Settings → Quit).
/// </summary>
public class PauseMenuFocusOrder : MonoBehaviour
{
    private static readonly string[] ButtonOrder =
    {
        "ResumeButton",
        "RestartButton",
        "SettingsButton",
        "JournalButton",
        "QuitButton"
    };

    void OnEnable()
    {
        Apply();
    }

    public void Apply()
    {
        var selectables = new List<Selectable>();
        foreach (string name in ButtonOrder)
        {
            Transform t = FindDeep(transform, name);
            if (t == null) continue;
            Selectable s = t.GetComponent<Selectable>();
            if (s != null) selectables.Add(s);
        }

        for (int i = 0; i < selectables.Count; i++)
        {
            Selectable cur = selectables[i];
            Navigation nav = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? selectables[i - 1] : selectables[selectables.Count - 1],
                selectOnDown = i < selectables.Count - 1 ? selectables[i + 1] : selectables[0]
            };
            cur.navigation = nav;
        }

        if (selectables.Count > 0 && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(selectables[0].gameObject);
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
