using UnityEngine;
using UnityEngine.UI;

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
        bool saver = ProgressionManager.Instance != null
            ? ProgressionManager.Instance.GetBatterySaver()
            : PlayerPrefs.GetInt(BATTERY_SAVER_KEY, 0) == 1;
        ApplyBatterySaver(saver);
        BackToMainMenu();
    }

    public void OpenSettings()
    {
        if (settingsPanel == null) return;
        if (settingsPanel.GetComponent<SettingsPanelBinder>() == null)
            settingsPanel.AddComponent<SettingsPanelBinder>();
        AudioManager.Instance?.PlayUIClick();
        UIPanelTransition.Show(settingsPanel);
    }

    public void OpenShop()
    {
        if (shopPanel == null) return;
        AudioManager.Instance?.PlayUIClick();
        UIPanelTransition.Show(shopPanel);
    }

    public void CloseShop()
    {
        if (shopPanel == null) return;
        AudioManager.Instance?.PlayUIClick();
        UIPanelTransition.Hide(shopPanel);
    }

    public void CloseSettings()
    {
        if (settingsPanel == null) return;
        AudioManager.Instance?.PlayUIClick();
        UIPanelTransition.Hide(settingsPanel);
    }

    public void OpenMenu()
    {
        if (menuPanel == null) return;
        AudioManager.Instance?.PlayUIClick();
        UIPanelTransition.Show(menuPanel);
        Time.timeScale = 0f;
    }

    public void CloseMenu()
    {
        if (menuPanel == null) return;
        AudioManager.Instance?.PlayUIClick();
        UIPanelTransition.Hide(menuPanel);
        Time.timeScale = 1f;
    }

    public void OpenCredits()
    {
        if (creditsPanel == null) return;
        AudioManager.Instance?.PlayUIClick();
        UIPanelTransition.Show(creditsPanel);
    }

    public void CloseCredits()
    {
        if (creditsPanel == null) return;
        AudioManager.Instance?.PlayUIClick();
        UIPanelTransition.Hide(creditsPanel);
    }

    public void ToggleBatterySaver(bool isOn)
    {
        ApplyBatterySaver(isOn);
        PlayerPrefs.SetInt(BATTERY_SAVER_KEY, isOn ? 1 : 0);
        PlayerPrefs.Save();
        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.SetBatterySaver(isOn);
    }

    private void ApplyBatterySaver(bool isOn)
    {
        Application.targetFrameRate = isOn ? 30 : 60;
    }

    public void OpenLevelSelect()
    {
        AudioManager.Instance?.PlayUIClick();
        if (mainMenuPanel != null) UIPanelTransition.Hide(mainMenuPanel);
        if (boardPanel != null) UIPanelTransition.HideImmediate(boardPanel);
        if (abilityBar != null) abilityBar.SetActive(false);

        if (levelSelectPanel != null)
        {
            UIPanelTransition.Show(levelSelectPanel);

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

    public void BackToMainMenu()
    {
        Time.timeScale = 1f;
        if (mainMenuPanel != null) UIPanelTransition.Show(mainMenuPanel);
        if (menuPanel != null) UIPanelTransition.HideImmediate(menuPanel);
        if (levelSelectPanel != null) UIPanelTransition.HideImmediate(levelSelectPanel);
        if (boardPanel != null) UIPanelTransition.HideImmediate(boardPanel);
        if (abilityBar != null) abilityBar.SetActive(false);
        if (settingsPanel != null) UIPanelTransition.HideImmediate(settingsPanel);
        if (shopPanel != null) UIPanelTransition.HideImmediate(shopPanel);
        if (creditsPanel != null) UIPanelTransition.HideImmediate(creditsPanel);
    }

    public void BacktoMainmenu2()
    {
        AudioManager.Instance?.PlayUIClick();
        if (menuPanel != null) UIPanelTransition.Hide(menuPanel);
        if (mainMenuPanel != null) UIPanelTransition.Show(mainMenuPanel);
        Time.timeScale = 1f;
    }

    public void StartLevel(int index)
    {
        AudioManager.Instance?.PlayUIConfirm();
        if (levelSelectPanel != null) UIPanelTransition.HideImmediate(levelSelectPanel);
        if (mainMenuPanel != null) UIPanelTransition.HideImmediate(mainMenuPanel);

        if (boardPanel != null)
        {
            boardPanel.SetActive(true);
            var cg = boardPanel.GetComponent<CanvasGroup>();
            if (cg != null) { cg.alpha = 1f; cg.interactable = true; cg.blocksRaycasts = true; }
        }
        if (abilityBar != null) abilityBar.SetActive(true);

        if (solitaireManager != null)
        {
            solitaireManager.levelManager.currentLevelIndex = index;
            solitaireManager.InitializeGame();
        }
    }

    public void StartDailyChallenge()
    {
        AudioManager.Instance?.PlayUIConfirm();
        if (mainMenuPanel != null) UIPanelTransition.HideImmediate(mainMenuPanel);
        if (levelSelectPanel != null) UIPanelTransition.HideImmediate(levelSelectPanel);

        if (boardPanel != null)
        {
            boardPanel.SetActive(true);
            var cg = boardPanel.GetComponent<CanvasGroup>();
            if (cg != null) { cg.alpha = 1f; cg.interactable = true; cg.blocksRaycasts = true; }
        }
        if (abilityBar != null) abilityBar.SetActive(true);

        if (DailyChallengeManager.Instance != null && solitaireManager != null)
        {
            LevelData dailyLevel = DailyChallengeManager.Instance.GenerateDailyLevel();
            solitaireManager.InitializeGame(dailyLevel);
        }
    }

    public void CloseSettingsPanel()
    {
        CloseSettings();
    }
}
