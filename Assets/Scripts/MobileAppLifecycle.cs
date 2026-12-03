using UnityEngine;

/// <summary>
/// iOS backgrounding: pause music, restore on resume. Keeps battery-saver FPS.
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

        // Prefer a stable mobile frame budget unless battery saver already set 30.
        if (PlayerPrefs.GetInt("BatterySaver", 0) != 1 && Application.targetFrameRate <= 0)
            Application.targetFrameRate = 60;

        Screen.sleepTimeout = SleepTimeout.SystemSetting;
        Application.runInBackground = false;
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
            if (musicWasPlaying && BackgroundMusicManager.Instance != null)
                BackgroundMusicManager.Instance.Resume();
        }
    }
}
