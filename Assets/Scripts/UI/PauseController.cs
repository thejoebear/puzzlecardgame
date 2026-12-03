using UnityEngine;

/// <summary>
/// Freezes gameplay time while the in-run MENU panel is open; restores on resume/close.
/// </summary>
public class PauseController : MonoBehaviour
{
    public GameObject menuPanel;
    private bool pausedByMenu;

    void Update()
    {
        if (menuPanel == null) return;
        bool shouldPause = menuPanel.activeInHierarchy;
        if (shouldPause == pausedByMenu) return;

        pausedByMenu = shouldPause;
        Time.timeScale = shouldPause ? 0f : 1f;

        if (shouldPause)
        {
            if (BackgroundMusicManager.Instance != null)
                BackgroundMusicManager.Instance.Pause();
        }
        else
        {
            if (BackgroundMusicManager.Instance != null)
                BackgroundMusicManager.Instance.Resume();
        }
    }

    void OnDisable()
    {
        if (pausedByMenu)
        {
            Time.timeScale = 1f;
            pausedByMenu = false;
        }
    }

    public static void Attach(MainMenuManager menu)
    {
        if (menu == null) return;
        PauseController pc = menu.GetComponent<PauseController>();
        if (pc == null) pc = menu.gameObject.AddComponent<PauseController>();
        pc.menuPanel = menu.menuPanel;
    }
}
