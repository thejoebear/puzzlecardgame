using UnityEngine;

/// <summary>
/// Applies landscape-aware safe-area padding to chrome panels (menus, settings, ability bar).
/// Does not retarget the solitaire board / tableau — that layout is owned by the playability PR.
/// </summary>
public class ChromeSafeAreaBootstrap : MonoBehaviour
{
    private static readonly string[] ChromePanelNames =
    {
        "MainMenuPanel",
        "SettingsPanel",
        "MenuPanel",
        "CreditsPanel",
        "LevelSelectPanel",
        "AbilityBar",
        "JournalPanel",
        "ShopPanel",
        "HowToPlayOverlay",
        "HUDCoinDisplay",
        "VictoryPanel",
        "GameOverPanel",
        "ModifierHud",
        "PlayFeedbackToast",
        "ToastRoot"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureChromeSafeAreas();
        // Keep chrome insets fresh across landscape flips / multitasking resizes.
        var watcher = new GameObject("ChromeSafeAreaWatcher");
        DontDestroyOnLoad(watcher);
        watcher.AddComponent<ChromeSafeAreaWatcher>();
    }

    private sealed class ChromeSafeAreaWatcher : MonoBehaviour
    {
        private Vector2Int lastSize;
        private Rect lastSafe;

        void Update()
        {
            if (lastSize.x == Screen.width && lastSize.y == Screen.height && lastSafe == Screen.safeArea)
                return;
            lastSize = new Vector2Int(Screen.width, Screen.height);
            lastSafe = Screen.safeArea;
            EnsureChromeSafeAreas();
        }
    }

    public static void EnsureChromeSafeAreas()
    {
        foreach (string name in ChromePanelNames)
        {
            GameObject go = GameObject.Find(name);
            if (go != null) EnsureOn(go);
        }

        // Also walk canvases for inactive panels Find can't see.
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas == null) continue;
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                foreach (string name in ChromePanelNames)
                {
                    if (t.name == name) EnsureOn(t.gameObject);
                }
            }
        }
    }

    public static void EnsureOn(GameObject panel)
    {
        if (panel == null) return;
        // Never attach chrome insets to the Board root — board safe-area is playability-owned.
        if (panel.name == "Board" || panel.name == "SafeAreaContainer" || panel.name.Contains("Tableau"))
            return;

        // Avoid double-inset when already inside the scene SafeAreaContainer.
        if (HasAncestorSafeArea(panel.transform))
        {
            EnsureChromeMargin(panel);
            SafeAreaCutoutGuard.EnsureOn(panel);
            return;
        }

        SafeAreaCutoutGuard.EnsureOn(panel);

        if (panel.GetComponent<SafeAreaController>() == null)
        {
            var sac = panel.AddComponent<SafeAreaController>();
            sac.chromeOnlyPadding = true;
            sac.extraNormalizedPadding = new Vector2(0.014f, 0.012f);
        }
        else
        {
            var sac = panel.GetComponent<SafeAreaController>();
            sac.chromeOnlyPadding = true;
            if (sac.extraNormalizedPadding == Vector2.zero)
                sac.extraNormalizedPadding = new Vector2(0.014f, 0.012f);
        }
    }

    private static bool HasAncestorSafeArea(Transform t)
    {
        t = t != null ? t.parent : null;
        while (t != null)
        {
            if (t.GetComponent<SafeAreaController>() != null) return true;
            if (t.name == "SafeAreaContainer") return true;
            t = t.parent;
        }
        return false;
    }

    /// <summary>
    /// Soft landscape margin for chrome that already lives inside the root safe area.
    /// Pads content via offsets instead of re-binding screen anchors.
    /// </summary>
    private static void EnsureChromeMargin(GameObject panel)
    {
        if (panel == null) return;
        if (panel.GetComponent<ChromeLandscapeMargin>() != null) return;
        panel.AddComponent<ChromeLandscapeMargin>();
    }
}

