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
        FeelFeedback.Ensure()?.UiClick();
        panel.SetActive(true);
        InitializeSidebar();
        if (allFactPacks != null && allFactPacks.Count > 0) SelectCategory(allFactPacks[0]);
    }

    public void CloseAtlas()
    {
        FeelFeedback.Ensure()?.UiClick();
        panel.SetActive(false);
    }

    private void InitializeSidebar()
    {
        if (categorySidebar == null || categoryButtonPrefab == null || allFactPacks == null) return;

        foreach (Transform child in categorySidebar) Destroy(child.gameObject);

        foreach (var pack in allFactPacks)
        {
            if (pack == null) continue;

            GameObject btnObj = Instantiate(categoryButtonPrefab, categorySidebar);
            var label = btnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = pack.category.ToString();

            Button btn = btnObj.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                FactPack captured = pack;
                btn.onClick.AddListener(() => SelectCategory(captured));
            }
        }
    }

    public void SelectCategory(FactPack pack)
    {
        selectedPack = pack;
        RefreshDetailView();
    }

    private void RefreshDetailView()
    {
        if (selectedPack == null || factsContent == null || factEntryPrefab == null) return;
        if (selectedPack.facts == null) return;

        if (categoryTitleText != null)
            categoryTitleText.text = selectedPack.category.ToString().ToUpper();
        
        // Clear old entries
        foreach (Transform child in factsContent) Destroy(child.gameObject);

        int collected = 0;
        foreach (string fact in selectedPack.facts)
        {
            bool discovered = CollectionManager.Instance != null && CollectionManager.Instance.IsFactDiscovered(fact);
            
            GameObject entry = Instantiate(factEntryPrefab, factsContent);
            TextMeshProUGUI txt = entry.GetComponentInChildren<TextMeshProUGUI>();
            if (txt == null) continue;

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

        int totalFacts = selectedPack.facts != null ? selectedPack.facts.Count : 0;
        float percent = totalFacts > 0 ? (float)collected / totalFacts : 0f;
        if (progressText != null)
            progressText.text = $"Restoration: {collected}/{totalFacts} ({Mathf.RoundToInt(percent * 100)}%)";
        if (progressFill != null) progressFill.fillAmount = percent;

        // Golden illumination effect if 100%
        if (categoryTitleText != null)
        {
            categoryTitleText.color = (totalFacts > 0 && collected == totalFacts)
                ? new Color(1f, 0.84f, 0f) // Gold
                : Color.white;
        }
    }

    private int GetCollectedCount(FactPack pack)
    {
        int count = 0;
        foreach (var f in pack.facts) if (CollectionManager.Instance.IsFactDiscovered(f)) count++;
        return count;
    }
}
