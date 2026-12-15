using UnityEngine;

/// <summary>
/// iOS/Android backgrounding: pause music, restore on resume. Keeps battery-saver FPS.
/// </summary>
public class MobileAppLifecycle : MonoBehaviour
{
    public static MobileAppLifecycle Instance { get; private set; }

    private bool musicWasPlaying;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("MobileAppLifecycle");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<MobileAppLifecycle>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (PlayerPrefs.GetInt("BatterySaver", 0) != 1 && Application.targetFrameRate <= 0)
            Application.targetFrameRate = 60;

        Screen.sleepTimeout = SleepTimeout.SystemSetting;
        Application.runInBackground = false;

        // Ship target is landscape iOS; keep autorotate within landscape only.
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        if (Screen.orientation != ScreenOrientation.LandscapeLeft
            && Screen.orientation != ScreenOrientation.LandscapeRight
            && Screen.orientation != ScreenOrientation.AutoRotation)
        {
            Screen.orientation = ScreenOrientation.AutoRotation;
        }
    }

    void OnApplicationPause(bool pauseStatus)
    {
        HandleFocus(!pauseStatus);
    }

    void OnApplicationFocus(bool hasFocus)
    {
        HandleFocus(hasFocus);
    }

    private void HandleFocus(bool focused)
    {
        if (!focused)
        {
            musicWasPlaying = BackgroundMusicManager.Instance != null && BackgroundMusicManager.Instance.IsPlaying;
            if (BackgroundMusicManager.Instance != null)
                BackgroundMusicManager.Instance.Pause();
            AudioListener.pause = true;
        }
        else
        {
            AudioListener.pause = false;
            // Don't un-pause music if the in-run pause menu still owns the freeze.
            bool menuPaused = Time.timeScale < 0.01f;
            if (musicWasPlaying && !menuPaused && BackgroundMusicManager.Instance != null)
                BackgroundMusicManager.Instance.Resume();
        }
    }
}
