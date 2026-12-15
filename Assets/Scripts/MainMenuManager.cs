using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuManager : MonoBehaviour
{
    public GameObject mainMenuPanel;
    public GameObject levelSelectPanel;
    public GameObject boardPanel;
    public GameObject abilityBar;
    public GameObject settingsPanel;
    public GameObject menuPanel;
    public GameObject creditsPanel;
    public GameObject shopPanel;

    public SolitaireManager solitaireManager;

    private const string BATTERY_SAVER_KEY = "BatterySaver";
    /// <summary>Unfinished cosmetics shop stays hidden for v1 App Store.</summary>
    public const bool ShopEnabled = false;
    private bool settingsControlsWired;
    private bool pauseMenuWired;

    void Start()
    {
        ApplyBatterySaver(PlayerPrefs.GetInt(BATTERY_SAVER_KEY, 0) == 1);
        SettingsPanelBinder.AttachTo(settingsPanel);
        PauseController.Attach(this);
        DailyArchiveNudge.Attach(this);
        HideShopUi();
        CreditsPanelBinder.AttachTo(creditsPanel);
        WirePlayButtonToContinue();
        EnsureConstellationMapButton();
        RefreshVersionFooter();
        RefreshPlayButtonLabel();
        BackToMainMenu();

        if (HowToPlayOverlay.ShouldAutoShow())
            HowToPlayOverlay.Ensure()?.Show(markSeen: true);
    }

    /// <summary>
    /// Primary CTA: jump into furthest unlocked campaign level.
    /// Falls back to the constellation map when there is no campaign progress yet
    /// and the player explicitly wants browsing — fresh saves still start Level 1.
    /// </summary>
    public void PlayCampaign()
    {
        int index = 0;
        if (ProgressionManager.Instance != null)
            index = ProgressionManager.Instance.GetContinueLevelIndex();

        // Brand-new save: start Level 1 immediately (hook), map stays available via Map button.
        StartLevel(index);
    }

    private void WirePlayButtonToContinue()
    {
        if (mainMenuPanel == null) return;
        Transform play = mainMenuPanel.transform.Find("ButtonContainer/PlayButton")
            ?? FindDeepChild(mainMenuPanel.transform, "PlayButton");
        if (play == null) return;
        var btn = play.GetComponent<UnityEngine.UI.Button>();
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(PlayCampaign);

        // Soft pulse so Play/Continue stays the hero action on the title screen
        var juice = play.GetComponent<UIButtonJuice>();
        if (juice == null) juice = play.gameObject.AddComponent<UIButtonJuice>();
        juice.SetPulse(true);
        juice.pulseScaleAmount = 0.505f;
        juice.pulseSpeed = 6.85f;
    }

    private void EnsureConstellationMapButton()
    {
        if (mainMenuPanel == null) return;
        if (FindDeepChild(mainMenuPanel.transform, "MapButton") != null) return;

        Transform play = FindDeepChild(mainMenuPanel.transform, "PlayButton");
        Transform container = play != null ? play.parent : mainMenuPanel.transform.Find("ButtonContainer");
        if (container == null || play == null) return;

        GameObject mapGo = Instantiate(play.gameObject, container);
        mapGo.name = "MapButton";
        mapGo.transform.SetSiblingIndex(play.GetSiblingIndex() + 1);

        var label = mapGo.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        if (label != null) label.text = "CONSTELLATION MAP";

        var btn = mapGo.GetComponent<UnityEngine.UI.Button>();
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OpenLevelSelect);
        }

        // Map is secondary — no pulse; keep Play as the only breathing CTA
        var mapJuice = mapGo.GetComponent<UIButtonJuice>();
        if (mapJuice != null) mapJuice.SetPulse(false);
    }

    private void RefreshPlayButtonLabel()
    {
        if (mainMenuPanel == null) return;
        Transform play = FindDeepChild(mainMenuPanel.transform, "PlayButton");
        if (play == null) return;
        var label = play.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        if (label == null) return;

        int index = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetContinueLevelIndex() : 0;
        if (index <= 0)
            label.text = "PLAY";
        else if (index >= 9 && index % 10 == 9)
            label.text = $"CONTINUE · BOSS L{index + 1}";
        else
            label.text = $"CONTINUE · L{index + 1}";
    }

    private static Transform FindDeepChild(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeepChild(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    public void OpenSettings()
    {
        if (settingsPanel != null)
        {
            SettingsPanelBinder.AttachTo(settingsPanel);
            settingsPanel.SetActive(true);
        }
        WireSettingsControls();
    }

    public void OpenShop()
    {
        // v1: shop unfinished — do not open a dead commerce surface.
        if (!ShopEnabled)
        {
            HideShopUi();
            PlayFeedbackToast.Ensure()?.Show("Astral Coins are earned from wins — no shop in this version.");
            return;
        }
        if (shopPanel != null) shopPanel.SetActive(true);
    }

    public void CloseShop()
    {
        if (shopPanel != null) shopPanel.SetActive(false);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void OpenMenu()
    {
        if (menuPanel != null) menuPanel.SetActive(true);
        WirePauseMenuControls();
    }

    public void CloseMenu()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
    }

    /// <summary>Pause MenuPanel SettingsButton has empty prefab listeners.</summary>
    private void WirePauseMenuControls()
    {
        if (pauseMenuWired || menuPanel == null) return;
        pauseMenuWired = true;

        foreach (var button in menuPanel.GetComponentsInChildren<Button>(true))
        {
            if (button == null) continue;
            if (button.name.IndexOf("Settings", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OpenSettings);
        }
    }

    private void CloseOverlayPanels()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
        if (shopPanel != null) shopPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(false);
    }

    public void OpenCredits()
    {
        if (creditsPanel != null)
        {
            CreditsPanelBinder.AttachTo(creditsPanel);
            creditsPanel.SetActive(true);
        }
    }

    public void CloseCredits()
    {
        if (creditsPanel != null) creditsPanel.SetActive(false);
    }

    public void OpenHowToPlay()
    {
        HowToPlayOverlay.Ensure()?.Show(markSeen: true);
    }

    public void ToggleBatterySaver(bool isOn)
    {
        ApplyBatterySaver(isOn);
        PlayerPrefs.SetInt(BATTERY_SAVER_KEY, isOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ApplyBatterySaver(bool isOn)
    {
        Application.targetFrameRate = isOn ? 30 : 60;
    }

    /// <summary>Prefab listeners are empty — bind Music/SFX/Battery at runtime once.</summary>
    private void WireSettingsControls()
    {
        if (settingsControlsWired || settingsPanel == null) return;
        settingsControlsWired = true;

        foreach (var slider in settingsPanel.GetComponentsInChildren<Slider>(true))
        {
            if (slider == null) continue;
            string n = slider.name;
            if (n.IndexOf("Music", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                float v = AudioManager.Instance != null ? AudioManager.Instance.GetMusicVolume() : 0.75f;
                slider.SetValueWithoutNotify(v);
                slider.onValueChanged.RemoveAllListeners();
                slider.onValueChanged.AddListener(vol =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(vol);
                });
            }
            else if (n.IndexOf("SFX", System.StringComparison.OrdinalIgnoreCase) >= 0
                     || n.IndexOf("Sound", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                float v = AudioManager.Instance != null ? AudioManager.Instance.GetSFXVolume() : 0.75f;
                slider.SetValueWithoutNotify(v);
                slider.onValueChanged.RemoveAllListeners();
                slider.onValueChanged.AddListener(vol =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.SetSFXVolume(vol);
                });
            }
        }

        foreach (var toggle in settingsPanel.GetComponentsInChildren<Toggle>(true))
        {
            if (toggle == null) continue;
            if (toggle.name.IndexOf("Battery", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
            toggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt(BATTERY_SAVER_KEY, 0) == 1);
            toggle.onValueChanged.RemoveAllListeners();
            toggle.onValueChanged.AddListener(ToggleBatterySaver);
        }
    }

    public void OpenLevelSelect()
    {
        TeardownBoardSession();
        CloseOverlayPanels();

        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (boardPanel != null) boardPanel.SetActive(false);
        if (abilityBar != null) abilityBar.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(false);
        HideShopUi();

        if (levelSelectPanel != null)
        {
            levelSelectPanel.SetActive(true);
            EnsureSafeArea(levelSelectPanel);

            CelestialSagaMap saga = levelSelectPanel.GetComponentInChildren<CelestialSagaMap>(true);
            if (saga != null)
            {
                saga.InitializeSagaMap();
            }
            else
            {
                GrandOrreryManager orrery = levelSelectPanel.GetComponent<GrandOrreryManager>();
                if (orrery != null && orrery.enabled) orrery.InitializeOrrery();
            }
        }
    }

    private static void EnsureSafeArea(GameObject host)
    {
        if (host == null) return;
        if (host.GetComponent<SafeAreaController>() == null
            && host.GetComponentInChildren<SafeAreaController>(true) == null)
            host.AddComponent<SafeAreaController>();
    }

    /// <summary>Alias for PlayCampaign — furthest unlocked level; map via Map button.</summary>
    public void ContinueCampaign() => PlayCampaign();

    /// <summary>Stops win/recycle work and hides end panels so menu/level-select cannot race rewards.</summary>
    private void TeardownBoardSession()
    {
        Time.timeScale = 1f;
        if (CelestialVFXManager.Instance != null)
            CelestialVFXManager.Instance.CancelWinSequence();

        if (AbilitySystem.Instance != null)
        {
            AbilitySystem.Instance.ClearNebulaPresentation();
            AbilitySystem.Instance.isNebulaActive = false;
            AbilitySystem.Instance.nebulaMovesRemaining = 0;
        }

        if (solitaireManager != null)
        {
            solitaireManager.StopAllCoroutines();
            solitaireManager.CancelStockReset();
            solitaireManager.InvalidateVisualCleanups();
            if (solitaireManager.victoryPanel != null) solitaireManager.victoryPanel.SetActive(false);
            if (solitaireManager.gameOverPanel != null) solitaireManager.gameOverPanel.SetActive(false);
        }
    }

    public void BackToMainMenu()
    {
        TeardownBoardSession();
        CloseOverlayPanels();

        if (CelestialVFXManager.Instance != null)
            CelestialVFXManager.Instance.FadeHUD(1f, 0.15f);

        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (boardPanel != null) boardPanel.SetActive(false);
        if (abilityBar != null) abilityBar.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
        HideShopUi();
        ModifierHud.Instance?.Hide();
        RefreshVersionFooter();
        RefreshPlayButtonLabel();
        DailyMenuBinder.Refresh(mainMenuPanel);
    }

    public void BacktoMainmenu2()
    {
        BackToMainMenu();
    }

    public void StartLevel(int index)
    {
        CloseOverlayPanels();
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(false);
        HideShopUi();

        if (boardPanel != null)
        {
            boardPanel.SetActive(true);
            LandscapePlayChrome.EnsureOn(boardPanel);
            EnsureSafeArea(boardPanel);
        }
        if (abilityBar != null) abilityBar.SetActive(true);

        if (solitaireManager != null && solitaireManager.levelManager != null)
        {
            solitaireManager.levelManager.currentLevelIndex = index;
            solitaireManager.InitializeGame();
        }
    }

    public void StartDailyChallenge()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(false);
        HideShopUi();
        if (settingsPanel != null) settingsPanel.SetActive(false);

        if (boardPanel != null)
        {
            boardPanel.SetActive(true);
            LandscapePlayChrome.EnsureOn(boardPanel);
            EnsureSafeArea(boardPanel);
        }
        if (abilityBar != null) abilityBar.SetActive(true);

        if (DailyChallengeManager.Instance != null && solitaireManager != null)
        {
            // Mark daily so RestartRound keeps this LevelData (index -1).
            if (solitaireManager.levelManager != null)
                solitaireManager.levelManager.currentLevelIndex = -1;
            // GenerateDailyLevel seeds Unity RNG for a shared daily deal (shuffle + mystery).
            // Restore after deal completes (SolitairePlayState.Enter) so campaign RNG is clean.
            var previousRng = UnityEngine.Random.state;
            LevelData dailyLevel = DailyChallengeManager.Instance.GenerateDailyLevel();
            solitaireManager.RequestRngRestoreAfterDeal(previousRng);
            solitaireManager.InitializeGame(dailyLevel);

            var brief = DailyChallengeManager.Instance.GetTodayBrief();
            bool clearedToday = ProgressionManager.Instance != null
                && ProgressionManager.Instance.HasClearedDailyToday();
            string toast;
            if (clearedToday)
            {
                string voidTease = DailyRetentionCopy.UpcomingVoidTease();
                if (!string.IsNullOrEmpty(voidTease) && brief.IsVoid)
                    toast = $"Void practice — streak safe. Next up: {voidTease}.";
                else if (!string.IsNullOrEmpty(voidTease))
                    toast = $"Practice run — streak safe. {voidTease}.";
                else
                    toast = brief.IsVoid
                        ? "Void practice — streak already claimed today."
                        : "Practice run — streak already claimed today.";
            }
            else
            {
                toast = brief.IsVoid
                    ? $"{VoidKickoffLabel(brief)} — {brief.OneLiner}"
                    : brief.OneLiner;
                if (ProgressionManager.Instance != null)
                {
                    int streak = ProgressionManager.Instance.GetDailyStreak();
                    if (streak == 2) toast += " · Triad in 1 clear";
                    else if (streak == 6) toast += " · Week streak in 1 clear";
                    else if (streak > 0)
                    {
                        int hours = DailyChallengeManager.HoursUntilLocalMidnight();
                        toast += hours <= 6
                            ? $" · {DailyRetentionCopy.DiesInClock(streak)}"
                            : $" · Streak {streak} on the line";
                    }
                    // Void-eve is baked into brief.OneLiner; Void-day / in-Nd still need the tease.
                    if (!brief.IsVoid && DailyChallengeManager.DaysUntilNextVoid() != 1)
                    {
                        string voidTease = DailyRetentionCopy.UpcomingVoidTease();
                        if (!string.IsNullOrEmpty(voidTease) && toast.IndexOf(voidTease, System.StringComparison.OrdinalIgnoreCase) < 0)
                            toast += $" · {voidTease}";
                    }
                }
            }
            PlayFeedbackToast.Ensure()?.Show(toast, 3.8f);
        }
    }

    private static string VoidKickoffLabel(DailyChallengeManager.DailyBrief brief)
    {
        switch (brief.VoidFlavor)
        {
            case DailyChallengeManager.VoidVariant.Fog: return "Fog Void";
            case DailyChallengeManager.VoidVariant.Deep: return "Deep Void";
            default: return "Tight Void";
        }
    }

    public void CloseSettingsPanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void HideShopUi()
    {
        if (shopPanel != null) shopPanel.SetActive(false);

        // Hide any ShopButton under the canvas / main menu (scene may still serialize it active).
        if (ShopEnabled) return;
        Transform[] roots =
        {
            mainMenuPanel != null ? mainMenuPanel.transform : null,
            transform.root
        };
        foreach (Transform root in roots)
        {
            if (root == null) continue;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name == "ShopButton")
                    t.gameObject.SetActive(false);
            }
        }
    }

    private void RefreshVersionFooter()
    {
        if (mainMenuPanel == null) return;
        Transform footer = mainMenuPanel.transform.Find("FooterText");
        if (footer == null) return;
        TextMeshProUGUI tmp = footer.GetComponent<TextMeshProUGUI>();
        if (tmp == null) return;
        tmp.text = $"v{Application.version} · landscape iOS · progress saved on device";
    }
}
