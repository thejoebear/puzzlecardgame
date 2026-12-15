using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Cosmetics shop placeholder. Must not spend Astral Coins until real unlocks exist
/// (App Store: no deceptive "purchase" that grants nothing).
/// </summary>
public class ShopManager : MonoBehaviour
{
    public TextMeshProUGUI coinText;
    public Button[] buyButtons;
    public int[] costs = { 50, 100, 200 };
    public bool purchasesEnabled = false; // flip when real unlocks ship

    void Awake()
    {
        // v1 ships with shop UI hidden; keep this component inert if somehow enabled.
        if (!MainMenuManager.ShopEnabled)
        {
            purchasesEnabled = false;
            gameObject.SetActive(false);
        }
    }

    void OnEnable()
    {
        if (!MainMenuManager.ShopEnabled)
        {
            gameObject.SetActive(false);
            return;
        }
        WireBuyButtons();
        RefreshUI();
        SetButtonsInteractable(purchasesEnabled);
    }

    private void WireBuyButtons()
    {
        if (buyButtons == null) return;
        for (int i = 0; i < buyButtons.Length; i++)
        {
            if (buyButtons[i] == null) continue;
            int index = i;
            buyButtons[i].onClick.RemoveAllListeners();
            buyButtons[i].onClick.AddListener(() => BuyItem(index));
        }
    }

    public void RefreshUI()
    {
        if (coinText != null && ProgressionManager.Instance != null)
            coinText.text = ProgressionManager.Instance.GetCoins().ToString();
    }

    public void BuyItem(int index)
    {
        if (!purchasesEnabled)
        {
            PlayFeedbackToast.Ensure()?.Show("Shop unlocks coming soon — earn Astral Coins from wins.");
            if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
            return;
        }

        if (index < 0 || index >= costs.Length) return;

        if (ProgressionManager.Instance != null && ProgressionManager.Instance.SpendCoins(costs[index]))
        {
            // Stub shop: spend is intentional until real unlocks ship; keep coin HUDs in sync
            RefreshUI();
            if (AbilitySystem.Instance != null) AbilitySystem.Instance.UpdateHUDCoins();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelWin();
        }
        else
        {
            PlayFeedbackToast.Ensure()?.Show("Not enough Astral Coins.");
            if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
        }
    }

    private void SetButtonsInteractable(bool on)
    {
        if (buyButtons == null) return;
        foreach (var b in buyButtons)
            if (b != null) b.interactable = on;
    }
}
