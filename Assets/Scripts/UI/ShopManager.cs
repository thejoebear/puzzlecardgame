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
        // Keep buttons clickable so the Coming Soon toast still teaches the fence.
        SetButtonsInteractable(true);
        if (!purchasesEnabled && buyButtons != null)
        {
            foreach (var btn in buyButtons)
            {
                if (btn == null) continue;
                var label = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null && label.text.IndexOf("Coming", System.StringComparison.OrdinalIgnoreCase) < 0)
                    label.text = "Coming Soon";
            }
        }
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
            int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
            PlayFeedbackToast.Ensure()?.Show(
                $"Shop coming soon — {AbilityEconomy.WalletCue(wallet)} fuels {AbilityEconomy.TierCostsLine()}", 2.2f);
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
            PlayFeedbackToast.Ensure()?.Show("Not enough Astral Coins.", 1.4f);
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
