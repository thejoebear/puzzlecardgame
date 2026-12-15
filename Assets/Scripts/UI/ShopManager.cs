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

    [Tooltip("Cosmetics shop is unfinished — refuse spends so ability coins stay intact.")]
    public bool purchasesEnabled = false;

    void OnEnable()
    {
        if (!MainMenuManager.ShopEnabled)
        {
            gameObject.SetActive(false);
            return;
        }
        RefreshUI();
        // Keep buttons clickable so the Coming Soon toast still teaches the fence.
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

    public void RefreshUI()
    {
        if (ProgressionManager.Instance != null && coinText != null)
        {
            coinText.text = ProgressionManager.Instance.GetCoins().ToString();
    }

    public void BuyItem(int index)
    {
        if (!purchasesEnabled)
        {
            Debug.Log("Shop purchases disabled until cosmetics are wired — Astral Coins stay for abilities.");
            int wallet = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
            PlayFeedbackToast.Ensure()?.Show(
                $"Shop coming soon — {AbilityEconomy.WalletCue(wallet)} fuels {AbilityEconomy.TierCostsLine()}", 2.2f);
            return;
        }

        if (index < 0 || index >= costs.Length) return;

        if (ProgressionManager.Instance != null && ProgressionManager.Instance.SpendCoins(costs[index]))
        {
            // Stub shop: spend is intentional until real unlocks ship; keep coin HUDs in sync
            RefreshUI();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelWin();
        }
        else
        {
            Debug.Log("Not enough coins!");
            PlayFeedbackToast.Ensure()?.Show("Not enough Astral Coins", 1.4f);
        }
    }

    private void SetButtonsInteractable(bool on)
    {
        if (buyButtons == null) return;
        foreach (var b in buyButtons)
            if (b != null) b.interactable = on;
    }
}
