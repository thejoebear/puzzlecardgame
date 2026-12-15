using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Explicit focus chain for the title MainMenuPanel primary actions.
/// </summary>
public class MainMenuFocusOrder : MonoBehaviour
{
    private static readonly string[] ButtonOrder =
    {
        "PlayButton",
        "MapButton",
        "DailyButton",
        "DailyChallengeButton",
        "SettingsButton",
        "CreditsButton",
        "HowToPlayButton",
        "JournalButton",
        "CollectionButton",
        "QuitButton"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas == null) continue;
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name == "MainMenuPanel" && t.GetComponent<MainMenuFocusOrder>() == null)
                    t.gameObject.AddComponent<MainMenuFocusOrder>();
            }
        }
    }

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
            if (s != null && s.gameObject.activeInHierarchy) selectables.Add(s);
        }

        if (selectables.Count == 0) return;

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

        if (EventSystem.current != null
            && (EventSystem.current.currentSelectedGameObject == null
                || !EventSystem.current.currentSelectedGameObject.activeInHierarchy))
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
