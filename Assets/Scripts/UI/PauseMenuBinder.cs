using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Polishes the in-run MenuPanel: clearer PAUSED title, resume hit target, settings path.
/// </summary>
public class PauseMenuBinder : MonoBehaviour
{
    private MainMenuManager menuManager;

    void OnEnable()
    {
        Apply();
    }

    public void Apply()
    {
        Transform title = FindDeep(transform, "MenuTitle");
        if (title != null)
        {
            var tmp = title.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = "PAUSED";
                tmp.fontSize = Mathf.Max(tmp.fontSize, 36f);
            }
        }

        EnlargeButton(FindDeep(transform, "ResumeButton"), "RESUME", minWidth: 260f, minHeight: 64f);
        EnlargeButton(FindDeep(transform, "RestartButton"), null, minWidth: 240f, minHeight: 56f);
        EnlargeButton(FindDeep(transform, "SettingsButton"), null, minWidth: 240f, minHeight: 56f);
        EnlargeButton(FindDeep(transform, "QuitButton"), "QUIT TO MENU", minWidth: 240f, minHeight: 56f);
        EnsureDimBackdrop();
        WireSettingsButton();
        ChromeSafeAreaBootstrap.EnsureOn(gameObject);
        if (GetComponent<PauseMenuFocusOrder>() == null)
            gameObject.AddComponent<PauseMenuFocusOrder>();
        GetComponent<PauseMenuFocusOrder>()?.Apply();
    }

    private static void EnlargeButton(Transform button, string labelOverride, float minWidth, float minHeight)
    {
        if (button == null) return;
        if (!string.IsNullOrEmpty(labelOverride))
        {
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = labelOverride;
        }

        RectTransform rt = button as RectTransform;
        if (rt != null)
            rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, minWidth), Mathf.Max(rt.sizeDelta.y, minHeight));
    }

    private void EnsureDimBackdrop()
    {
        if (transform.Find("PauseDim") != null) return;

        GameObject dim = new GameObject("PauseDim", typeof(RectTransform), typeof(Image));
        dim.transform.SetParent(transform, false);
        dim.transform.SetAsFirstSibling();
        RectTransform rt = dim.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-2000f, -2000f);
        rt.offsetMax = new Vector2(2000f, 2000f);
        Image img = dim.GetComponent<Image>();
        img.color = new Color(0.02f, 0.04f, 0.1f, 0.55f);
        img.raycastTarget = true;

        // Tap outside frame resumes.
        var btn = dim.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            if (menuManager != null) menuManager.CloseMenu();
            else gameObject.SetActive(false);
        });
    }

    private void WireSettingsButton()
    {
        Transform settings = FindDeep(transform, "SettingsButton");
        if (settings == null || menuManager == null) return;
        var btn = settings.GetComponent<Button>();
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() =>
        {
            // Keep pause menu open underneath so closing settings returns to PAUSED.
            menuManager.OpenSettings();
        });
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

    public static void AttachTo(GameObject menuPanel, MainMenuManager menu)
    {
        if (menuPanel == null) return;
        PauseMenuBinder binder = menuPanel.GetComponent<PauseMenuBinder>();
        if (binder == null) binder = menuPanel.AddComponent<PauseMenuBinder>();
        binder.menuManager = menu;
        binder.Apply();
    }
}
