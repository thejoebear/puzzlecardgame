using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// High-impact: when Victory / Game Over / Credits open, move gamepad focus to a primary action
/// so controller players are not stuck with no selection.
/// </summary>
public class EndPanelFocusOrder : MonoBehaviour
{
    private static readonly string[] PreferredButtons =
    {
        "ContinueButton",
        "NextButton",
        "NextLevelButton",
        "RetryButton",
        "RestartButton",
        "PlayAgainButton",
        "MapButton",
        "MenuButton",
        "MainMenuButton",
        "CloseButton",
        "BackButton"
    };

    private static readonly string[] PanelNames =
    {
        "VictoryPanel",
        "GameOverPanel",
        "CreditsPanel"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas == null) continue;
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                foreach (string name in PanelNames)
                {
                    if (t.name == name && t.GetComponent<EndPanelFocusOrder>() == null)
                        t.gameObject.AddComponent<EndPanelFocusOrder>();
                }
            }
        }
    }

    void OnEnable()
    {
        ChromeSafeAreaBootstrap.EnsureOn(gameObject);
        AccessibilityRuntime.Ensure()?.ApplyAll();
        ApplyFocus();
    }

    public void ApplyFocus()
    {
        var selectables = new List<Selectable>();
        foreach (string name in PreferredButtons)
        {
            Transform t = FindDeep(transform, name);
            if (t == null) continue;
            Selectable s = t.GetComponent<Selectable>();
            if (s != null && s.interactable && s.gameObject.activeInHierarchy)
                selectables.Add(s);
        }

        if (selectables.Count == 0)
        {
            foreach (var b in GetComponentsInChildren<Button>(true))
            {
                if (b != null && b.interactable && b.gameObject.activeInHierarchy)
                    selectables.Add(b);
            }
        }

        for (int i = 0; i < selectables.Count; i++)
        {
            Selectable cur = selectables[i];
            Navigation nav = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? selectables[i - 1] : selectables[selectables.Count - 1],
                selectOnDown = i < selectables.Count - 1 ? selectables[i + 1] : selectables[0],
                selectOnLeft = i > 0 ? selectables[i - 1] : selectables[selectables.Count - 1],
                selectOnRight = i < selectables.Count - 1 ? selectables[i + 1] : selectables[0]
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
