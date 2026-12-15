using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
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
    public Image progressFill;

    [Header("Data")]
    public List<FactPack> allFactPacks;

    [Header("Readability")]
    public float entrySpacing = 10f;
    public Color sidebarSelected = new Color(0.35f, 0.55f, 0.95f, 0.55f);
    public Color sidebarIdle = new Color(1f, 1f, 1f, 0.08f);
    public Color sidebarComplete = new Color(0.85f, 0.68f, 0.2f, 0.35f);

    private FactPack selectedPack;
    private readonly Dictionary<FactPack, Button> sidebarButtons = new Dictionary<FactPack, Button>();
    private Coroutine revealRoutine;
    private TextMeshProUGUI summaryLabel;
    private VerticalLayoutGroup factsLayout;

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        CollectionManager.OnCategoryBatchDiscovered += HandleBatchDiscovered;
    }

    void OnDisable()
    {
        CollectionManager.OnCategoryBatchDiscovered -= HandleBatchDiscovered;
    }

    private void HandleBatchDiscovered(CardCategory category, int newCount)
    {
        if (panel != null && panel.activeInHierarchy && selectedPack != null && selectedPack.category == category)
            RefreshDetailView(animateNew: true);
        else
            RefreshSidebarStyles();
    }

    public void OpenAtlas()
    {
        if (panel != null) panel.SetActive(true);
        EnsureFactsLayout();
        EnsureSummaryLabel();
        InitializeSidebar();

        FactPack openPack = selectedPack;
        if (openPack == null && allFactPacks != null && allFactPacks.Count > 0)
            openPack = PickBestCategoryToShow();

        if (openPack != null) SelectCategory(openPack, animateNew: true);
        UpdateGlobalSummary();
    }

    public void CloseAtlas()
    {
        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
            revealRoutine = null;
        }

        if (CollectionManager.Instance != null)
            CollectionManager.Instance.ClearSessionHighlights();

        if (panel != null) panel.SetActive(false);
    }

    private FactPack PickBestCategoryToShow()
    {
        if (allFactPacks == null || allFactPacks.Count == 0) return null;

        FactPack bestPartial = null;
        int bestRemaining = int.MaxValue;

        foreach (var pack in allFactPacks)
        {
            if (pack == null) continue;
            int collected = GetCollectedCount(pack);
            int total = Mathf.Max(1, pack.FactCount);
            if (collected > 0 && collected < total)
            {
                int remaining = total - collected;
                if (remaining < bestRemaining)
                {
                    bestRemaining = remaining;
                    bestPartial = pack;
                }
            }
        }

        return bestPartial != null ? bestPartial : allFactPacks[0];
    }

    private void InitializeSidebar()
    {
        if (categorySidebar == null || categoryButtonPrefab == null) return;

        EnsureSidebarLayout();
        foreach (Transform child in categorySidebar) Destroy(child.gameObject);
        sidebarButtons.Clear();

        if (allFactPacks == null) return;

        var ordered = new List<FactPack>(allFactPacks);
        ordered.RemoveAll(p => p == null);
        ordered.Sort((a, b) => ((int)a.category).CompareTo((int)b.category));

        foreach (var pack in ordered)
        {
            GameObject btnObj = Instantiate(categoryButtonPrefab, categorySidebar);
            var layout = btnObj.GetComponent<LayoutElement>();
            if (layout == null) layout = btnObj.AddComponent<LayoutElement>();
            layout.minHeight = 52f;
            layout.preferredHeight = 54f;
            layout.flexibleWidth = 1f;

            ConfigureSidebarButton(btnObj, pack);

            Button btn = btnObj.GetComponent<Button>();
            if (btn != null)
            {
                FactPack captured = pack;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SelectCategory(captured, animateNew: false));
                sidebarButtons[pack] = btn;
            }
        }

        RefreshSidebarStyles();
    }

    private void EnsureSidebarLayout()
    {
        var layout = categorySidebar.GetComponent<VerticalLayoutGroup>();
        if (layout == null) layout = categorySidebar.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        layout.spacing = 8f;
        layout.padding = new RectOffset(6, 6, 8, 8);

        var fitter = categorySidebar.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = categorySidebar.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void ConfigureSidebarButton(GameObject btnObj, FactPack pack)
    {
        int collected = GetCollectedCount(pack);
        int total = Mathf.Max(1, pack.FactCount);
        bool complete = collected >= total && total > 0;

        TextMeshProUGUI[] labels = btnObj.GetComponentsInChildren<TextMeshProUGUI>(true);
        string name = pack.category.ToString();
        string progress = complete ? "COMPLETE" : $"{collected}/{total}";

        if (labels != null && labels.Length > 0)
        {
            labels[0].text = $"{name}\n<size=80%>{progress}</size>";
            labels[0].richText = true;
            labels[0].alignment = TextAlignmentOptions.Center;
            labels[0].enableWordWrapping = true;
            if (labels[0].fontSize > 18f) labels[0].fontSize = 16f;
        }

        RectTransform rt = btnObj.transform as RectTransform;
        if (rt != null && rt.sizeDelta.y < 52f)
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, 52f);
    }

    public void SelectCategory(FactPack pack)
    {
        SelectCategory(pack, animateNew: false);
    }

    public void SelectCategory(FactPack pack, bool animateNew)
    {
        selectedPack = pack;
        RefreshSidebarStyles();
        RefreshDetailView(animateNew);
    }

    private void RefreshSidebarStyles()
    {
        foreach (var kvp in sidebarButtons)
        {
            FactPack pack = kvp.Key;
            Button btn = kvp.Value;
            if (pack == null || btn == null) continue;

            Image img = btn.GetComponent<Image>();
            if (img == null) continue;

            int collected = GetCollectedCount(pack);
            int total = Mathf.Max(1, pack.FactCount);
            bool complete = collected >= total;
            bool selected = pack == selectedPack;

            if (selected) img.color = sidebarSelected;
            else if (complete) img.color = sidebarComplete;
            else img.color = sidebarIdle;

            ConfigureSidebarButton(btn.gameObject, pack);
        }
    }

    private void RefreshDetailView(bool animateNew)
    {
        if (selectedPack == null) return;
        EnsureFactsLayout();

        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
            revealRoutine = null;
        }

        string catName = selectedPack.category.ToString();
        if (categoryTitleText != null)
            categoryTitleText.text = catName.ToUpperInvariant();

        if (factsContent != null)
        {
            foreach (Transform child in factsContent) Destroy(child.gameObject);
        }

        int collected = 0;
        int total = selectedPack.FactCount;
        var newViews = new List<AtlasFactEntryView>();

        for (int i = 0; i < total; i++)
        {
            bool discovered = CollectionManager.Instance != null &&
                              CollectionManager.Instance.IsFactDiscovered(selectedPack, i);
            bool isNew = discovered && CollectionManager.Instance != null &&
                         CollectionManager.Instance.WasDiscoveredThisSession(selectedPack, i);

            if (discovered) collected++;

            if (factsContent == null || factEntryPrefab == null) continue;

            GameObject entry = Instantiate(factEntryPrefab, factsContent);
            AtlasFactEntryView view = AtlasFactEntryView.Bind(entry);
            bool categoryComplete = collected == total; // temporary; fixed after loop
            view.Apply(
                i,
                selectedPack.GetTitle(i),
                selectedPack.GetBody(i),
                discovered,
                isNew,
                false);

            if (animateNew && isNew)
                newViews.Add(view);
        }

        bool fullyRestored = total > 0 && collected >= total;

        // Second pass for complete accent once we know.
        if (fullyRestored && factsContent != null)
        {
            int idx = 0;
            foreach (Transform child in factsContent)
            {
                var view = child.GetComponent<AtlasFactEntryView>();
                if (view == null) continue;
                bool discovered = CollectionManager.Instance != null &&
                                  CollectionManager.Instance.IsFactDiscovered(selectedPack, idx);
                bool isNew = discovered && CollectionManager.Instance != null &&
                             CollectionManager.Instance.WasDiscoveredThisSession(selectedPack, idx);
                view.Apply(
                    idx,
                    selectedPack.GetTitle(idx),
                    selectedPack.GetBody(idx),
                    discovered,
                    isNew,
                    true);
                idx++;
            }
        }

        float percent = total > 0 ? (float)collected / total : 0f;
        if (progressText != null)
        {
            progressText.text = fullyRestored
                ? $"Constellation restored · {collected}/{total}"
                : $"Restoration {collected}/{total} · {Mathf.RoundToInt(percent * 100f)}%";
        }

        if (progressFill != null) progressFill.fillAmount = percent;

        if (categoryTitleText != null)
        {
            categoryTitleText.color = fullyRestored
                ? new Color(1f, 0.84f, 0.35f)
                : new Color(0.92f, 0.95f, 1f);
        }

        UpdateGlobalSummary();

        if (animateNew && newViews.Count > 0)
            revealRoutine = StartCoroutine(AnimateNewEntries(newViews));
    }

    private IEnumerator AnimateNewEntries(List<AtlasFactEntryView> views)
    {
        for (int i = 0; i < views.Count; i++)
        {
            if (views[i] != null)
                yield return views[i].PlayRevealPulse(0.04f * i);
        }

        revealRoutine = null;
    }

    private void EnsureFactsLayout()
    {
        if (factsContent == null) return;

        factsLayout = factsContent.GetComponent<VerticalLayoutGroup>();
        if (factsLayout == null)
            factsLayout = factsContent.gameObject.AddComponent<VerticalLayoutGroup>();

        factsLayout.childAlignment = TextAnchor.UpperCenter;
        factsLayout.childControlHeight = false;
        factsLayout.childControlWidth = true;
        factsLayout.childForceExpandHeight = false;
        factsLayout.childForceExpandWidth = true;
        factsLayout.spacing = entrySpacing;
        factsLayout.padding = new RectOffset(8, 12, 8, 16);

        ContentSizeFitter fitter = factsContent.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = factsContent.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
    }

    private void EnsureSummaryLabel()
    {
        if (summaryLabel != null || categoryTitleText == null) return;

        Transform existing = categoryTitleText.transform.parent != null
            ? categoryTitleText.transform.parent.Find("AtlasSummary")
            : null;

        GameObject go;
        if (existing != null) go = existing.gameObject;
        else
        {
            go = new GameObject("AtlasSummary", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(categoryTitleText.transform.parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            RectTransform titleRt = categoryTitleText.rectTransform;
            rt.anchorMin = titleRt.anchorMin;
            rt.anchorMax = titleRt.anchorMax;
            rt.pivot = titleRt.pivot;
            rt.sizeDelta = new Vector2(titleRt.sizeDelta.x, 28f);
            rt.anchoredPosition = titleRt.anchoredPosition + new Vector2(0f, -34f);
        }

        summaryLabel = go.GetComponent<TextMeshProUGUI>();
        summaryLabel.fontSize = 15f;
        summaryLabel.color = new Color(0.7f, 0.78f, 0.92f, 0.9f);
        summaryLabel.alignment = TextAlignmentOptions.Left;
        summaryLabel.raycastTarget = false;
    }

    private void UpdateGlobalSummary()
    {
        if (summaryLabel == null || allFactPacks == null) return;

        int totalFacts = 0;
        int totalCollected = 0;
        int completeCats = 0;

        foreach (var pack in allFactPacks)
        {
            if (pack == null) continue;
            int n = pack.FactCount;
            int c = GetCollectedCount(pack);
            totalFacts += n;
            totalCollected += c;
            if (n > 0 && c >= n) completeCats++;
        }

        summaryLabel.text = totalFacts > 0
            ? $"Eternal Atlas · {totalCollected}/{totalFacts} leaves · {completeCats}/{allFactPacks.Count} constellations"
            : "Eternal Atlas";
    }

    private int GetCollectedCount(FactPack pack)
    {
        if (CollectionManager.Instance != null)
            return CollectionManager.Instance.GetCollectedCount(pack);

        return 0;
    }
}
