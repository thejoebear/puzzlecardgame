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
            MaybeDailyPauseHint();
        }
        else
        {
            if (BackgroundMusicManager.Instance != null)
                BackgroundMusicManager.Instance.Resume();
        }
    }

    private void MaybeDailyPauseHint()
    {
        SolitaireManager sol = Object.FindAnyObjectByType<SolitaireManager>();
        if (sol == null || sol.activeLevel == null || !sol.activeLevel.isDailyChallenge) return;
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.HasClearedDailyToday()) return;

        string tipId = "daily_pause_hint_" + DailyChallengeManager.TodayYmd();
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.HasSeenTip(tipId)) return;
        if (ProgressionManager.Instance != null) ProgressionManager.Instance.MarkTipSeen(tipId);

        int streak = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetDailyStreak() : 0;
        string msg = streak > 0
            ? $"Paused on Daily — streak {streak} still needs a clear."
            : "Paused on Daily Archive — clear once to start a streak.";
        PlayFeedbackToast.Ensure()?.Show(msg, 2.8f);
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
