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
        RefreshUI();
        SetButtonsInteractable(purchasesEnabled);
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
            RefreshUI();
            FeelFeedback.Ensure()?.StarIgnite(transform.position);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUnlock();
        }
        else
        {
            Debug.Log("Not enough coins!");
            FeelFeedback.Ensure()?.InvalidMove(transform.position);
        }
    }

    private void SetButtonsInteractable(bool on)
    {
        if (buyButtons == null) return;
        foreach (var b in buyButtons)
            if (b != null) b.interactable = on;
    }
}
