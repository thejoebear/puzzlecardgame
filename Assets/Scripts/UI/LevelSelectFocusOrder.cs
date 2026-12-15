using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Focus helpers for constellation / level select chrome (back + pagination).
/// Individual level nodes stay pointer-first; this covers persistent controls.
/// </summary>
public class LevelSelectFocusOrder : MonoBehaviour
{
    private static readonly string[] Candidates =
    {
        "BackButton",
        "PrevPageButton",
        "NextPageButton",
        "PreviousButton",
        "NextButton",
        "PageLeft",
        "PageRight"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas == null) continue;
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name == "LevelSelectPanel" && t.GetComponent<LevelSelectFocusOrder>() == null)
                    t.gameObject.AddComponent<LevelSelectFocusOrder>();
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
            if (s != null) selectables.Add(s);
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

        if (selectables.Count > 0 && EventSystem.current != null
            && gameObject.activeInHierarchy
            && EventSystem.current.currentSelectedGameObject == null)
        {
            EventSystem.current.SetSelectedGameObject(selectables[0].gameObject);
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
