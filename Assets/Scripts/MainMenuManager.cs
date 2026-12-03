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

    void Start()
    {
        ApplyBatterySaver(PlayerPrefs.GetInt(BATTERY_SAVER_KEY, 0) == 1);
        SettingsPanelBinder.AttachTo(settingsPanel);
        PauseController.Attach(this);
        HideShopUi();
        CreditsPanelBinder.AttachTo(creditsPanel);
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
    }

    public void CloseMenu()
    {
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

    public void OpenLevelSelect()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (boardPanel != null) boardPanel.SetActive(false);
        if (abilityBar != null) abilityBar.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(false);
        HideShopUi();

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

    /// <summary>Continue into the furthest unlocked campaign level (available; Play still opens the map).</summary>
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
        if (creditsPanel != null) creditsPanel.SetActive(false);
        HideShopUi();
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
        HideShopUi();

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
        HideShopUi();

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
