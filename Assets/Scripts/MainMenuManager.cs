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

    void Start()
    {
        ApplyBatterySaver(PlayerPrefs.GetInt(BATTERY_SAVER_KEY, 0) == 1);
        SettingsPanelBinder.AttachTo(settingsPanel);
        PauseController.Attach(this);
        RefreshVersionFooter();
        BackToMainMenu();

        if (HowToPlayOverlay.ShouldAutoShow())
            HowToPlayOverlay.Ensure()?.Show(markSeen: true);
    }

    public void OpenSettings()
    {
        if (settingsPanel != null)
        {
            SettingsPanelBinder.AttachTo(settingsPanel);
            settingsPanel.SetActive(true);
        }
    }

    public void OpenShop()
    {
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
    }

    public void CloseMenu()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
    }

    public void OpenCredits()
    {
        if (creditsPanel != null) creditsPanel.SetActive(true);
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

    public void OpenLevelSelect()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (boardPanel != null) boardPanel.SetActive(false);
        if (abilityBar != null) abilityBar.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(false);

        if (levelSelectPanel != null)
        {
            levelSelectPanel.SetActive(true);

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

    /// <summary>Continue into the furthest unlocked campaign level (ship-friendly Play path).</summary>
    public void ContinueCampaign()
    {
        int index = 0;
        if (ProgressionManager.Instance != null)
            index = ProgressionManager.Instance.GetContinueLevelIndex();
        StartLevel(index);
    }

    public void BackToMainMenu()
    {
        Time.timeScale = 1f;
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (menuPanel != null) menuPanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (boardPanel != null) boardPanel.SetActive(false);
        if (abilityBar != null) abilityBar.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        ModifierHud.Instance?.Hide();
        RefreshVersionFooter();
    }

    public void BacktoMainmenu2()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    public void StartLevel(int index)
    {
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(false);

        if (boardPanel != null) boardPanel.SetActive(true);
        if (abilityBar != null) abilityBar.SetActive(true);

        if (solitaireManager != null)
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

        if (boardPanel != null) boardPanel.SetActive(true);
        if (abilityBar != null) abilityBar.SetActive(true);

        if (DailyChallengeManager.Instance != null && solitaireManager != null)
        {
            // Mark daily so RestartRound keeps this LevelData (index -1).
            solitaireManager.levelManager.currentLevelIndex = -1;
            LevelData dailyLevel = DailyChallengeManager.Instance.GenerateDailyLevel();
            solitaireManager.InitializeGame(dailyLevel);
        }
    }

    public void CloseSettingsPanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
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
