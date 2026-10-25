using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Binds SettingsPanel Music/SFX sliders and BatterySaver toggle to AudioManager + ProgressionManager.
/// Attach to SettingsPanel (or auto-added by UiRuntimeBootstrap).
/// </summary>
public class SettingsPanelBinder : MonoBehaviour
{
    public Slider musicSlider;
    public Slider sfxSlider;
    public Toggle batterySaverToggle;

    private bool suppressCallbacks;

    void OnEnable()
    {
        ResolveRefs();
        SyncFromSave();
        WireListeners(true);
    }

    void OnDisable()
    {
        WireListeners(false);
    }

    private void ResolveRefs()
    {
        if (musicSlider == null)
        {
            var t = transform.Find("MusicSlider") ?? FindDeep(transform, "MusicSlider");
            if (t != null) musicSlider = t.GetComponentInChildren<Slider>(true);
        }
        if (sfxSlider == null)
        {
            var t = transform.Find("SFXSlider") ?? FindDeep(transform, "SFXSlider");
            if (t != null) sfxSlider = t.GetComponentInChildren<Slider>(true);
        }
        if (batterySaverToggle == null)
        {
            var t = transform.Find("BatterySaverToggle") ?? FindDeep(transform, "BatterySaverToggle");
            if (t != null) batterySaverToggle = t.GetComponent<Toggle>();
        }
    }

    private void SyncFromSave()
    {
        suppressCallbacks = true;
        float music = 0.75f;
        float sfx = 0.75f;
        bool saver = false;

        if (ProgressionManager.Instance != null)
        {
            var data = ProgressionManager.Instance.GetSaveData();
            music = data.musicVolume;
            sfx = data.sfxVolume;
            saver = data.batterySaver;
        }
        else if (AudioManager.Instance != null)
        {
            music = AudioManager.Instance.GetMusicVolume();
            sfx = AudioManager.Instance.GetSFXVolume();
        }

        if (musicSlider != null) musicSlider.SetValueWithoutNotify(music);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sfx);
        if (batterySaverToggle != null) batterySaverToggle.SetIsOnWithoutNotify(saver);
        suppressCallbacks = false;
    }

    private void WireListeners(bool on)
    {
        if (musicSlider != null)
        {
            musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
            if (on) musicSlider.onValueChanged.AddListener(OnMusicChanged);
        }
        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
            if (on) sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }
        if (batterySaverToggle != null)
        {
            batterySaverToggle.onValueChanged.RemoveListener(OnBatteryChanged);
            if (on) batterySaverToggle.onValueChanged.AddListener(OnBatteryChanged);
        }
    }

    private void OnMusicChanged(float v)
    {
        if (suppressCallbacks) return;
        if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(v);
        else if (ProgressionManager.Instance != null) ProgressionManager.Instance.SetVolumes(v, ProgressionManager.Instance.GetSaveData().sfxVolume);
    }

    private void OnSfxChanged(float v)
    {
        if (suppressCallbacks) return;
        if (AudioManager.Instance != null) AudioManager.Instance.SetSFXVolume(v);
        else if (ProgressionManager.Instance != null) ProgressionManager.Instance.SetVolumes(ProgressionManager.Instance.GetSaveData().musicVolume, v);
    }

    private void OnBatteryChanged(bool on)
    {
        if (suppressCallbacks) return;
        var menu = Object.FindAnyObjectByType<MainMenuManager>();
        if (menu != null) menu.ToggleBatterySaver(on);
        else if (ProgressionManager.Instance != null) ProgressionManager.Instance.SetBatterySaver(on);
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
