using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class EternalAtlasUI : MonoBehaviour
{
    public static EternalAtlasUI Instance;

    [Header("UI Panels")]
    public GameObject panel;
    public Transform categorySidebar;
    public Transform factsContent;
    
    [Header("Prefabs")]
    public GameObject categoryButtonPrefab;
    public GameObject factEntryPrefab;

    [Header("Detail View")]
    public TextMeshProUGUI categoryTitleText;
    public TextMeshProUGUI progressText;
    public UnityEngine.UI.Image progressFill;

    [Header("Data")]
    public List<FactPack> allFactPacks;
    private FactPack selectedPack;

    void Awake()
    {
        Instance = this;
    }

    public void OpenAtlas()
    {
        panel.SetActive(true);
        InitializeSidebar();
        if (allFactPacks.Count > 0) SelectCategory(allFactPacks[0]);
    }

    public void CloseAtlas()
    {
        panel.SetActive(false);
    }

    private void InitializeSidebar()
    {
        foreach (Transform child in categorySidebar) Destroy(child.gameObject);

        foreach (var pack in allFactPacks)
        {
            GameObject btnObj = Instantiate(categoryButtonPrefab, categorySidebar);
            btnObj.GetComponentInChildren<TextMeshProUGUI>().text = pack.category.ToString();
            
            Button btn = btnObj.GetComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => SelectCategory(pack));

            // Show mini completion count
            int count = GetCollectedCount(pack);
            // Could add a completion star when GetCollectedCount(pack) == pack.Count
        }
    }

    public void SelectCategory(FactPack pack)
    {
        selectedPack = pack;
        RefreshDetailView();
    }

    private void RefreshDetailView()
    {
        if (selectedPack == null) return;

        categoryTitleText.text = selectedPack.category.ToString().ToUpper();
        
        // Clear old entries
        foreach (Transform child in factsContent) Destroy(child.gameObject);

        int collected = 0;
        int total = 0;
        foreach (string fact in selectedPack.EnumerateAtlasFacts())
        {
            total++;
            bool discovered = CollectionManager.Instance.IsFactDiscovered(fact);

            GameObject entry = Instantiate(factEntryPrefab, factsContent);
            TextMeshProUGUI txt = entry.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null)
            {
                txt.textWrappingMode = TextWrappingModes.Normal;
                txt.overflowMode = TextOverflowModes.Ellipsis;
                txt.enableAutoSizing = true;
                txt.fontSizeMin = 10f;
                txt.fontSizeMax = 14f;
            }

            if (discovered)
            {
                txt.text = $"• {fact}";
                txt.color = Color.white;
                collected++;
            }
            else
            {
                txt.text = "• <i>Hidden Archive</i> (Complete this topic to reveal)";
                txt.color = new Color(1, 1, 1, 0.2f);
            }
        }

        if (total <= 0) total = 1;
        float percent = (float)collected / total;
        progressText.text = $"Restoration: {collected}/{total} ({Mathf.RoundToInt(percent * 100)}%)";
        if (progressFill != null) progressFill.fillAmount = percent;

        categoryTitleText.color = collected == total
            ? new Color(1f, 0.84f, 0f)
            : Color.white;
    }

    private int GetCollectedCount(FactPack pack)
    {
        int count = 0;
        foreach (var f in pack.EnumerateAtlasFacts())
        {
            if (CollectionManager.Instance.IsFactDiscovered(f)) count++;
        }
        return count;
    }
}
