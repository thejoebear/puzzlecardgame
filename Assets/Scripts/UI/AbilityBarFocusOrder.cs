using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Horizontal explicit focus across ability buttons + common board chrome actions.
/// </summary>
public class AbilityBarFocusOrder : MonoBehaviour
{
    private static readonly string[] Candidates =
    {
        "AstralSightButton",
        "GravitationalPullButton",
        "NebulaButton",
        "Ability1",
        "Ability2",
        "Ability3",
        "UndoButton",
        "HintButton",
        "PauseButton",
        "MenuButton"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas == null) continue;
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name == "AbilityBar" && t.GetComponent<AbilityBarFocusOrder>() == null)
                    t.gameObject.AddComponent<AbilityBarFocusOrder>();
            }
        }
    }

    void OnEnable() => Apply();

    public void Apply()
    {
        var selectables = new List<Selectable>();
        foreach (string name in Candidates)
        {
            Transform t = FindDeep(transform, name);
            if (t == null) continue;
            Selectable s = t.GetComponent<Selectable>();
            if (s != null && s.interactable) selectables.Add(s);
        }

        // Fallback: any Button under the bar.
        if (selectables.Count == 0)
        {
            foreach (var b in GetComponentsInChildren<Button>(true))
            {
                if (b != null && b.interactable) selectables.Add(b);
            }
        }

        for (int i = 0; i < selectables.Count; i++)
        {
            Selectable cur = selectables[i];
            Navigation nav = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = i > 0 ? selectables[i - 1] : selectables[selectables.Count - 1],
                selectOnRight = i < selectables.Count - 1 ? selectables[i + 1] : selectables[0]
            };
            cur.navigation = nav;
        }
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
