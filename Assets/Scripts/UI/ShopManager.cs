using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopManager : MonoBehaviour
{
    public TextMeshProUGUI coinText;
    public TextMeshProUGUI[] itemLabels;
    public Button[] buyButtons;
    public int[] costs = { 50, 100, 200 };

    private static readonly string[] ItemNames =
    {
        "Scholar's Quill (+1 Astral Sight)",
        "Gravity Well (+1 Gravitational Pull)",
        "Cosmic Veil (+1 Nebula)",
        "Cosmic Card Back (equip constellation backs)"
    };

    void OnEnable()
    {
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (ProgressionManager.Instance == null) return;

        if (coinText != null)
            coinText.text = ProgressionManager.Instance.GetCoins().ToString();

        for (int i = 0; i < buyButtons.Length; i++)
        {
            bool owned = ProgressionManager.Instance.IsShopOwned(i);
            int cost = ProgressionManager.Instance.GetShopCost(i);

            if (itemLabels != null && i < itemLabels.Length && itemLabels[i] != null)
            {
                string name = i < ItemNames.Length ? ItemNames[i] : $"Item {i}";
                itemLabels[i].text = owned ? $"{name}\nOwned" : $"{name}\n{cost}★";
            }

            if (buyButtons[i] != null)
            {
                bool cosmeticCycle = i == 3 && owned;
                buyButtons[i].interactable = !owned || cosmeticCycle;
                var label = buyButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                if (label != null)
                {
                    if (cosmeticCycle) label.text = "Cycle Back";
                    else label.text = owned ? "Owned" : (ProgressionManager.Instance.ShopCreditCharges > 0 ? "Claim Free" : $"Buy {cost}");
                }
            }
        }
    }

    public void BuyItem(int index)
    {
        if (ProgressionManager.Instance == null) return;

        if (ProgressionManager.Instance.TryPurchaseShopItem(index))
        {
            RefreshUI();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCelestialCleanup();
        }
        else
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
            if (index >= 0 && index < buyButtons.Length && buyButtons[index] != null)
            {
                var juice = buyButtons[index].GetComponent<UIButtonJuice>();
                if (juice != null) juice.Shake();
            }
        }
    }
}
