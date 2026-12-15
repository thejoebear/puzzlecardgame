using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

/// <summary>
/// Freezes gameplay while the in-run MENU (or settings opened over it) is up.
/// Uses unscaled-friendly pause so a11y UI and resume stay responsive.
/// </summary>
public class PauseController : MonoBehaviour
{
    public GameObject menuPanel;
    public GameObject settingsPanel;
    private bool pausedByUi;
    private bool musicPausedByUs;
    private bool settingsWasOpen;

    void Update()
    {
        HandleBackGesture();
        RestoreFocusAfterSettingsClose();

        bool shouldPause = IsPauseSurfaceOpen();
        if (shouldPause == pausedByUi) return;

        pausedByUi = shouldPause;
        Time.timeScale = shouldPause ? 0f : 1f;

        if (shouldPause)
        {
            if (BackgroundMusicManager.Instance != null && BackgroundMusicManager.Instance.IsPlaying)
            {
                BackgroundMusicManager.Instance.Pause();
                musicPausedByUs = true;
            }
        }
        else
        {
            if (musicPausedByUs && BackgroundMusicManager.Instance != null)
            {
                BackgroundMusicManager.Instance.Resume();
                musicPausedByUs = false;
            }
        }
    }

    private void RestoreFocusAfterSettingsClose()
    {
        bool settingsOpen = settingsPanel != null && settingsPanel.activeInHierarchy;
        if (settingsWasOpen && !settingsOpen && menuPanel != null && menuPanel.activeInHierarchy)
        {
            var focus = menuPanel.GetComponent<PauseMenuFocusOrder>();
            if (focus != null) focus.Apply();
            else if (EventSystem.current != null)
            {
                Transform resume = FindDeep(menuPanel.transform, "ResumeButton");
                if (resume != null)
                    EventSystem.current.SetSelectedGameObject(resume.gameObject);
            }
        }
        settingsWasOpen = settingsOpen;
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

    private bool IsPauseSurfaceOpen()
    {
        bool menuOpen = menuPanel != null && menuPanel.activeInHierarchy;
        bool settingsOverGame = settingsPanel != null && settingsPanel.activeInHierarchy && IsGameplayVisible();
        return menuOpen || settingsOverGame;
    }

    private bool IsGameplayVisible()
    {
        MainMenuManager menu = GetComponent<MainMenuManager>();
        if (menu == null) return true;
        return menu.boardPanel != null && menu.boardPanel.activeInHierarchy
            && (menu.mainMenuPanel == null || !menu.mainMenuPanel.activeInHierarchy);
    }

    private void HandleBackGesture()
    {
        bool back = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        bool pauseToggle = false;
        if (Gamepad.current != null)
        {
            if (Gamepad.current.startButton.wasPressedThisFrame
                || Gamepad.current.selectButton.wasPressedThisFrame)
                pauseToggle = true;
            if (Gamepad.current.bButton.wasPressedThisFrame
                || Gamepad.current.buttonEast.wasPressedThisFrame)
                back = true;
        }

        // Start/Select toggles pause during a run (does not close settings — B/ESC does).
        if (pauseToggle && IsGameplayVisible())
        {
            if (settingsPanel != null && settingsPanel.activeInHierarchy)
            {
                settingsPanel.SetActive(false);
                return;
            }
            if (menuPanel != null)
                menuPanel.SetActive(!menuPanel.activeInHierarchy);
            return;
        }

        // Android back / ESC / gamepad B: close settings first, then pause menu.
        if (!back) return;

        if (settingsPanel != null && settingsPanel.activeInHierarchy)
        {
            settingsPanel.SetActive(false);
            return;
        }

        if (menuPanel != null && menuPanel.activeInHierarchy)
        {
            menuPanel.SetActive(false);
            return;
        }

        // Open pause only during an active board session.
        if (IsGameplayVisible() && menuPanel != null && !menuPanel.activeInHierarchy)
            menuPanel.SetActive(true);
    }

    void OnDisable()
    {
        if (pausedByUi)
        {
            Time.timeScale = 1f;
            pausedByUi = false;
            if (musicPausedByUs && BackgroundMusicManager.Instance != null)
            {
                BackgroundMusicManager.Instance.Resume();
                musicPausedByUs = false;
            }
        }
    }

    public static void Attach(MainMenuManager menu)
    {
        if (menu == null) return;
        PauseController pc = menu.GetComponent<PauseController>();
        if (pc == null) pc = menu.gameObject.AddComponent<PauseController>();
        pc.menuPanel = menu.menuPanel;
        pc.settingsPanel = menu.settingsPanel;
        PauseMenuBinder.AttachTo(menu.menuPanel, menu);
    }
}
