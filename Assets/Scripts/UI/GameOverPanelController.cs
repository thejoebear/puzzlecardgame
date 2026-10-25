using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Ensures Game Over / no-moves panel exposes Undo, Restart, and Menu actions with clear copy.
/// </summary>
public class GameOverPanelController : MonoBehaviour
{
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI subtext;
    public Button undoButton;
    public Button restartButton;
    public Button menuButton;

    private SolitaireManager manager;
    private MainMenuManager menuManager;

    void Awake()
    {
        ResolveRefs();
    }

    void OnEnable()
    {
        ResolveRefs();
        WireButtons();
        RefreshCopy();
    }

    public void Prepare(SolitaireManager solitaireManager)
    {
        manager = solitaireManager;
        menuManager = Object.FindAnyObjectByType<MainMenuManager>();
        ResolveRefs();
        EnsureUndoButton();
        WireButtons();
        RefreshCopy();
        gameObject.SetActive(true);
    }

    private void ResolveRefs()
    {
        if (titleText == null)
        {
            var t = transform.Find("TitleText") ?? FindDeep(transform, "TitleText");
            if (t != null) titleText = t.GetComponent<TextMeshProUGUI>();
        }
        if (subtext == null)
        {
            var t = transform.Find("Subtext") ?? FindDeep(transform, "Subtext");
            if (t != null) subtext = t.GetComponent<TextMeshProUGUI>();
        }
        if (restartButton == null)
        {
            var t = FindDeep(transform, "RestartButton");
            if (t != null) restartButton = t.GetComponent<Button>();
        }
        if (menuButton == null)
        {
            var t = FindDeep(transform, "MenuButton");
            if (t != null) menuButton = t.GetComponent<Button>();
        }
        if (undoButton == null)
        {
            var t = FindDeep(transform, "UndoButton");
            if (t != null) undoButton = t.GetComponent<Button>();
        }
    }

    private void EnsureUndoButton()
    {
        if (undoButton != null) return;
        Transform container = FindDeep(transform, "ButtonContainer") ?? transform;
        GameObject go = new GameObject("UndoButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(container, false);
        go.transform.SetAsFirstSibling();

        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(220f, 56f);

        var img = go.GetComponent<Image>();
        img.color = new Color(0.25f, 0.45f, 0.7f, 1f);

        undoButton = go.GetComponent<Button>();

        GameObject labelGo = new GameObject("Text", typeof(RectTransform));
        labelGo.transform.SetParent(go.transform, false);
        var lrt = labelGo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        var tmp = labelGo.AddComponent<TextMeshProUGUI>();
        tmp.text = "Undo";
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 28f;
        tmp.color = Color.white;
    }

    private void WireButtons()
    {
        if (manager == null) manager = Object.FindAnyObjectByType<SolitaireManager>();
        if (menuManager == null) menuManager = Object.FindAnyObjectByType<MainMenuManager>();

        if (undoButton != null)
        {
            undoButton.onClick.RemoveAllListeners();
            undoButton.onClick.AddListener(OnUndo);
        }
        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(OnRestart);
        }
        if (menuButton != null)
        {
            menuButton.onClick.RemoveAllListeners();
            menuButton.onClick.AddListener(OnMenu);
        }
    }

    private void RefreshCopy()
    {
        if (titleText != null) titleText.text = "No Moves Left";
        if (subtext != null)
            subtext.text = "Undo the last play, restart this level, or return to the menu.";
    }

    private void OnUndo()
    {
        gameObject.SetActive(false);
        if (manager != null)
        {
            manager.Undo();
            if (!(manager.GetCurrentState() is SolitairePlayState))
                manager.ChangeState(new SolitairePlayState(manager));
        }
    }

    private void OnRestart()
    {
        gameObject.SetActive(false);
        if (manager != null) manager.RestartRound();
    }

    private void OnMenu()
    {
        gameObject.SetActive(false);
        Time.timeScale = 1f;
        if (menuManager != null) menuManager.BackToMainMenu();
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }
}
