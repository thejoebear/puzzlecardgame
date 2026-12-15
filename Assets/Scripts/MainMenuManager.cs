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
  //  public GameObject MenuPanel;

    public SolitaireManager solitaireManager;

    private const string BATTERY_SAVER_KEY = "BatterySaver";

    void Start()
    {
        ApplyBatterySaver(PlayerPrefs.GetInt(BATTERY_SAVER_KEY, 0) == 1);
        BackToMainMenu();
    }

    public void OpenSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void OpenShop()
    {
        if (shopPanel != null) shopPanel.SetActive(true);
        // Unfinished cosmetics: remind once that Astral Coins stay for abilities.
        if (ProgressionManager.Instance == null
            || !ProgressionManager.Instance.HasSeenTip(AbilityTips.ShopFence))
        {
            if (ProgressionManager.Instance != null)
                ProgressionManager.Instance.MarkTipSeen(AbilityTips.ShopFence);
            int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
            PlayFeedbackToast.Ensure()?.Show(
                $"Shop coming soon — {AbilityEconomy.WalletCue(wallet)} fuels {AbilityEconomy.TierCostsLine()}", 2.4f);
        }
        ShopManager shop = shopPanel != null ? shopPanel.GetComponentInChildren<ShopManager>(true) : null;
        if (shop != null) shop.RefreshUI();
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

    public void BackToMainMenu()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (menuPanel != null) menuPanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (boardPanel != null) boardPanel.SetActive(false);
        if (abilityBar != null) abilityBar.SetActive(false);
        
    }

    public void BacktoMainmenu2()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
             
    }

    public void StartLevel(int index)
    {
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        //if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        
        if (boardPanel != null) boardPanel.SetActive(true);
        ShowAbilityBar();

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

        if (boardPanel != null) boardPanel.SetActive(true);
        ShowAbilityBar();

        if (DailyChallengeManager.Instance != null && solitaireManager != null)
        {
            LevelData dailyLevel = DailyChallengeManager.Instance.GenerateDailyLevel();
            solitaireManager.InitializeGame(dailyLevel);
        }
    }
    public void CloseSettingsPanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void ShowAbilityBar()
    {
        if (abilityBar != null) abilityBar.SetActive(true);
        // Sync coin costs/affordance as soon as the bar appears.
        if (AbilitySystem.Instance != null)
            AbilitySystem.Instance.UpdateHUDCoins();
    }
}
