using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class EternalAtlasUI : MonoBehaviour
{
    public enum LeafFilter
    {
        All = 0,
        Restored = 1,
        Sealed = 2,
        Unread = 3
    }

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
    private TextMeshProUGUI categoryBlurbLabel;
    private TextMeshProUGUI emptyCoachLabel;
    private GameObject emptyStatePanel;
    private TextMeshProUGUI emptyStateTitle;
    private TextMeshProUGUI emptyStateBody;
    private Button emptyClearSearchButton;
    private Button emptyShowAllButton;
    private VerticalLayoutGroup factsLayout;
    private ScrollRect factsScroll;
    private AtlasLeafDetailPanel leafDetail;
    private LeafFilter leafFilter = LeafFilter.All;
    private Transform filterBar;
    private readonly Dictionary<LeafFilter, Image> filterChips = new Dictionary<LeafFilter, Image>();
    private readonly List<int> visibleLeafIndices = new List<int>();
    private TMP_InputField searchField;
    private string searchQuery = string.Empty;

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
        FeelFeedback.Ensure()?.UiClick();
        if (panel != null) panel.SetActive(true);
        EnsureFactsLayout();
        EnsureSummaryLabel();
        EnsureFilterBar();
        EnsureLeafDetail();
        InitializeSidebar();
        // If the player has unread restores, land on NEW so unlocks feel immediately browsable.
        if (CollectionManager.Instance != null && CollectionManager.Instance.GetUnreadNewCount() > 0)
            leafFilter = LeafFilter.Unread;
        else if (leafFilter == LeafFilter.Unread)
            leafFilter = LeafFilter.All;
        RefreshFilterChipStyles();

        FactPack openPack = selectedPack;
        if (openPack == null && allFactPacks != null && allFactPacks.Count > 0)
            openPack = PickBestCategoryToShow();

        if (openPack != null) SelectCategory(openPack, animateNew: true);
        UpdateGlobalSummary();
        FirstSessionHook.Instance?.NotifyAtlasOpened();
    }

    public void CloseAtlas()
    {
        FeelFeedback.Ensure()?.UiClick();
        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
            revealRoutine = null;
        }

        if (leafDetail != null) leafDetail.Hide();

        if (CollectionManager.Instance != null)
        {
            if (selectedPack != null)
                CollectionManager.Instance.MarkPackSeen(selectedPack);
            CollectionManager.Instance.ClearSessionHighlights();
        }

        if (searchField != null)
        {
            searchQuery = string.Empty;
            searchField.SetTextWithoutNotify(string.Empty);
        }

        if (panel != null) panel.SetActive(false);
        if (MainMenuManager.Instance != null)
            MainMenuManager.Instance.RefreshAtlasBadge();
    }

    private void EnsureLeafDetail()
    {
        if (panel == null) return;
        leafDetail = AtlasLeafDetailPanel.Ensure(panel.transform);
        leafDetail?.SetPageProvider(ResolveLeafPage);
    }

    private void EnsureFilterBar()
    {
        if (filterBar != null || progressText == null || progressText.transform.parent == null) return;

        Transform parent = progressText.transform.parent;
        Transform existing = parent.Find("AtlasFilterBar");
        GameObject barGo = existing != null ? existing.gameObject : null;
        if (barGo == null)
        {
            barGo = new GameObject("AtlasFilterBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            barGo.transform.SetParent(parent, false);
            RectTransform rt = barGo.GetComponent<RectTransform>();
            RectTransform progressRt = progressText.rectTransform;
            rt.anchorMin = progressRt.anchorMin;
            rt.anchorMax = progressRt.anchorMax;
            rt.pivot = progressRt.pivot;
            rt.sizeDelta = new Vector2(Mathf.Max(320f, progressRt.sizeDelta.x), 32f);
            rt.anchoredPosition = progressRt.anchoredPosition + new Vector2(0f, -52f);
        }

        filterBar = barGo.transform;
        var layout = barGo.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.spacing = 8f;
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = false;
        layout.padding = new RectOffset(0, 0, 0, 0);

        filterChips.Clear();
        CreateFilterChip(LeafFilter.All, "ALL");
        CreateFilterChip(LeafFilter.Restored, "RESTORED");
        CreateFilterChip(LeafFilter.Sealed, "SEALED");
        CreateFilterChip(LeafFilter.Unread, "NEW");
        EnsureSearchField();
        RefreshFilterChipStyles();
    }

    private void EnsureSearchField()
    {
        if (searchField != null || filterBar == null) return;

        Transform existing = filterBar.parent != null ? filterBar.parent.Find("AtlasSearch") : null;
        GameObject go = existing != null ? existing.gameObject : null;
        if (go == null)
        {
            go = new GameObject("AtlasSearch", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField));
            go.transform.SetParent(filterBar.parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            RectTransform filterRt = filterBar as RectTransform;
            rt.anchorMin = filterRt.anchorMin;
            rt.anchorMax = filterRt.anchorMax;
            rt.pivot = filterRt.pivot;
            rt.sizeDelta = new Vector2(Mathf.Max(280f, filterRt.sizeDelta.x), 34f);
            rt.anchoredPosition = filterRt.anchoredPosition + new Vector2(0f, -36f);
        }

        Image bg = go.GetComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.14f, 0.85f);

        // Text area
        Transform textT = go.transform.Find("Text");
        GameObject textGo = textT != null ? textT.gameObject : null;
        if (textGo == null)
        {
            textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(go.transform, false);
        }
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(12f, 4f);
        textRt.offsetMax = new Vector2(-12f, -4f);
        TextMeshProUGUI text = textGo.GetComponent<TextMeshProUGUI>();
        text.fontSize = 15f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;

        Transform phT = go.transform.Find("Placeholder");
        GameObject phGo = phT != null ? phT.gameObject : null;
        if (phGo == null)
        {
            phGo = new GameObject("Placeholder", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            phGo.transform.SetParent(go.transform, false);
        }
        RectTransform phRt = phGo.GetComponent<RectTransform>();
        phRt.anchorMin = Vector2.zero;
        phRt.anchorMax = Vector2.one;
        phRt.offsetMin = new Vector2(12f, 4f);
        phRt.offsetMax = new Vector2(-12f, -4f);
        TextMeshProUGUI ph = phGo.GetComponent<TextMeshProUGUI>();
        ph.fontSize = 15f;
        ph.fontStyle = FontStyles.Italic;
        ph.color = new Color(0.7f, 0.78f, 0.9f, 0.55f);
        ph.text = "Search titles & leaves…";
        ph.alignment = TextAlignmentOptions.MidlineLeft;
        ph.raycastTarget = false;

        searchField = go.GetComponent<TMP_InputField>();
        searchField.textComponent = text;
        searchField.placeholder = ph;
        searchField.textViewport = textRt;
        searchField.contentType = TMP_InputField.ContentType.Standard;
        searchField.lineType = TMP_InputField.LineType.SingleLine;
        searchField.onValueChanged.RemoveAllListeners();
        searchField.onValueChanged.AddListener(OnSearchChanged);
        if (!string.IsNullOrEmpty(searchQuery))
            searchField.SetTextWithoutNotify(searchQuery);
    }

    private void OnSearchChanged(string value)
    {
        searchQuery = value ?? string.Empty;
        RefreshDetailView(animateNew: false);
    }

    private void CreateFilterChip(LeafFilter filter, string label)
    {
        string name = $"Filter_{filter}";
        Transform existing = filterBar.Find(name);
        GameObject go = existing != null ? existing.gameObject : null;
        if (go == null)
        {
            go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(filterBar, false);
        }

        var layout = go.GetComponent<LayoutElement>();
        layout.preferredWidth = (filter == LeafFilter.All || filter == LeafFilter.Unread) ? 64f : 100f;
        layout.preferredHeight = 28f;

        Image img = go.GetComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.08f);

        Button btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.RemoveAllListeners();
        LeafFilter captured = filter;
        btn.onClick.AddListener(() => SetLeafFilter(captured));

        Transform labelT = go.transform.Find("Label");
        GameObject labelGo = labelT != null ? labelT.gameObject : null;
        if (labelGo == null)
        {
            labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(go.transform, false);
        }

        RectTransform lrt = labelGo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = labelGo.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 13f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        filterChips[filter] = img;
    }

    private void SetLeafFilter(LeafFilter filter)
    {
        if (leafFilter == filter) return;
        leafFilter = filter;
        RefreshFilterChipStyles();
        RefreshDetailView(animateNew: false);
    }

    private void RefreshFilterChipStyles()
    {
        foreach (var kvp in filterChips)
        {
            bool on = kvp.Key == leafFilter;
            kvp.Value.color = on
                ? new Color(0.35f, 0.55f, 0.95f, 0.65f)
                : new Color(1f, 1f, 1f, 0.08f);
        }
    }

    private bool PassesFilter(int index, bool discovered)
    {
        switch (leafFilter)
        {
            case LeafFilter.Restored:
                return discovered;
            case LeafFilter.Sealed:
                return !discovered;
            case LeafFilter.Unread:
                return discovered &&
                       CollectionManager.Instance != null &&
                       CollectionManager.Instance.WasDiscoveredThisSession(selectedPack, index);
            default:
                return true;
        }
    }

    private bool PassesSearch(int index)
    {
        if (string.IsNullOrWhiteSpace(searchQuery) || selectedPack == null) return true;
        string q = searchQuery.Trim();
        string title = selectedPack.GetTitle(index) ?? string.Empty;
        string body = selectedPack.GetBody(index) ?? string.Empty;
        return title.IndexOf(q, System.StringComparison.OrdinalIgnoreCase) >= 0
            || body.IndexOf(q, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void HandleLeafSelected(AtlasFactEntryView view)
    {
        if (view == null || !view.Discovered) return;
        EnsureLeafDetail();
        bool hasPrev = FindNeighborDiscoveredIndex(view.Index, -1) >= 0;
        bool hasNext = FindNeighborDiscoveredIndex(view.Index, 1) >= 0;
        leafDetail?.Show(view.Index, view.Title, view.Body, view.Category, hasPrev, hasNext);
        if (CollectionManager.Instance != null && selectedPack != null)
            CollectionManager.Instance.MarkFactSeen(selectedPack, view.Index);
    }

    private AtlasLeafDetailPanel.LeafPage? ResolveLeafPage(int fromIndex, int delta)
    {
        if (selectedPack == null || delta == 0) return null;
        int next = FindNeighborDiscoveredIndex(fromIndex, delta);
        if (next < 0) return null;

        if (CollectionManager.Instance != null)
            CollectionManager.Instance.MarkFactSeen(selectedPack, next);

        return new AtlasLeafDetailPanel.LeafPage
        {
            index = next,
            title = selectedPack.GetTitle(next),
            body = selectedPack.GetBody(next),
            category = selectedPack.category,
            hasPrev = FindNeighborDiscoveredIndex(next, -1) >= 0,
            hasNext = FindNeighborDiscoveredIndex(next, 1) >= 0
        };
    }

    private int FindNeighborDiscoveredIndex(int fromIndex, int direction)
    {
        if (selectedPack == null || CollectionManager.Instance == null) return -1;
        int step = direction >= 0 ? 1 : -1;
        for (int i = fromIndex + step; i >= 0 && i < selectedPack.FactCount; i += step)
        {
            if (CollectionManager.Instance.IsFactDiscovered(selectedPack, i))
                return i;
        }
        return -1;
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
        int unread = CollectionManager.Instance != null
            ? CollectionManager.Instance.GetUnreadCount(pack)
            : 0;

        TextMeshProUGUI[] labels = btnObj.GetComponentsInChildren<TextMeshProUGUI>(true);
        string name = pack.category.ToString();
        string progress = complete ? "COMPLETE" : $"{collected}/{total}";
        if (unread > 0)
            progress = $"NEW {unread} · {progress}";

        if (labels != null && labels.Length > 0)
        {
            labels[0].text = $"{name}\n<size=80%>{progress}</size>";
            labels[0].richText = true;
            labels[0].alignment = TextAlignmentOptions.Center;
            labels[0].enableWordWrapping = true;
            if (labels[0].fontSize > 18f) labels[0].fontSize = 16f;
            if (unread > 0)
                labels[0].color = new Color(1f, 0.86f, 0.45f, 1f);
            else if (complete)
                labels[0].color = new Color(1f, 0.84f, 0.35f, 1f);
            else
                labels[0].color = Color.white;
        }

        // Unread pip on the button corner.
        Transform pipT = btnObj.transform.Find("UnreadPip");
        GameObject pipGo = pipT != null ? pipT.gameObject : null;
        if (pipGo == null)
        {
            pipGo = new GameObject("UnreadPip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            pipGo.transform.SetParent(btnObj.transform, false);
            RectTransform pipRt = pipGo.GetComponent<RectTransform>();
            pipRt.anchorMin = new Vector2(1f, 1f);
            pipRt.anchorMax = new Vector2(1f, 1f);
            pipRt.pivot = new Vector2(1f, 1f);
            pipRt.sizeDelta = new Vector2(10f, 10f);
            pipRt.anchoredPosition = new Vector2(-4f, -4f);
            Image pipImg = pipGo.GetComponent<Image>();
            pipImg.color = new Color(1f, 0.78f, 0.28f, 1f);
            pipImg.raycastTarget = false;
        }
        pipGo.SetActive(unread > 0);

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
        // Leaving a category marks its restored leaves as "seen" so NEW pulses don't repeat.
        if (selectedPack != null && selectedPack != pack && CollectionManager.Instance != null)
            CollectionManager.Instance.MarkPackSeen(selectedPack);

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
        EnsureFilterBar();

        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
            revealRoutine = null;
        }

        string catName = selectedPack.category.ToString();
        if (categoryTitleText != null)
            categoryTitleText.text = catName.ToUpperInvariant();
        EnsureCategoryBlurbLabel();
        if (categoryBlurbLabel != null)
        {
            categoryBlurbLabel.text = selectedPack.GetCategoryBlurb();
            categoryBlurbLabel.color = Color.Lerp(
                new Color(0.75f, 0.82f, 0.95f, 0.95f),
                AtlasCategoryPalette.For(selectedPack.category),
                0.35f);
        }

        if (factsContent != null)
        {
            foreach (Transform child in factsContent) Destroy(child.gameObject);
        }
        // Destroyed with factsContent children — rebuild on demand.
        emptyStatePanel = null;
        emptyStateTitle = null;
        emptyStateBody = null;
        emptyClearSearchButton = null;
        emptyShowAllButton = null;

        visibleLeafIndices.Clear();
        int collected = 0;
        int total = selectedPack.FactCount;
        int visibleCount = 0;
        var newViews = new List<AtlasFactEntryView>();
        bool fullyRestored = false;

        // Pre-count for complete accent.
        for (int i = 0; i < total; i++)
        {
            if (CollectionManager.Instance != null && CollectionManager.Instance.IsFactDiscovered(selectedPack, i))
                collected++;
        }
        fullyRestored = total > 0 && collected >= total;

        for (int i = 0; i < total; i++)
        {
            bool discovered = CollectionManager.Instance != null &&
                              CollectionManager.Instance.IsFactDiscovered(selectedPack, i);
            if (!PassesFilter(i, discovered)) continue;
            if (!PassesSearch(i)) continue;

            bool isNew = discovered && CollectionManager.Instance != null &&
                         CollectionManager.Instance.WasDiscoveredThisSession(selectedPack, i);

            visibleLeafIndices.Add(i);
            visibleCount++;

            if (factsContent == null || factEntryPrefab == null) continue;

            GameObject entry = Instantiate(factEntryPrefab, factsContent);
            AtlasFactEntryView view = AtlasFactEntryView.Bind(entry);
            view.Apply(
                i,
                selectedPack.GetTitle(i),
                selectedPack.GetBody(i),
                discovered,
                isNew,
                fullyRestored && discovered,
                selectedPack.category);
            view.BindClick(HandleLeafSelected);

            if (animateNew && isNew)
                newViews.Add(view);
        }

        float percent = total > 0 ? (float)collected / total : 0f;
        if (progressText != null)
        {
            string filterNote = leafFilter == LeafFilter.All ? "" : $" · showing {visibleCount}";
            progressText.text = fullyRestored
                ? $"✦ Constellation restored · {collected}/{total}{filterNote}"
                : $"Restoration {collected}/{total} · {Mathf.RoundToInt(percent * 100f)}%{filterNote}";
        }

        if (progressFill != null)
        {
            progressFill.fillAmount = percent;
            progressFill.color = fullyRestored
                ? new Color(1f, 0.84f, 0.35f, 1f)
                : AtlasCategoryPalette.For(selectedPack.category);
        }

        if (categoryTitleText != null)
        {
            categoryTitleText.color = fullyRestored
                ? new Color(1f, 0.84f, 0.35f)
                : Color.Lerp(new Color(0.92f, 0.95f, 1f), AtlasCategoryPalette.For(selectedPack.category), 0.35f);
        }

        UpdateEmptyCoach(collected, total, visibleCount);
        UpdateGlobalSummary();

        if (animateNew && newViews.Count > 0)
            revealRoutine = StartCoroutine(AnimateNewEntries(newViews));
        else
            ScrollFactsToTop();
    }

    private IEnumerator AnimateNewEntries(List<AtlasFactEntryView> views)
    {
        yield return null; // let layout rebuild
        if (views.Count > 0 && views[0] != null)
            ScrollToEntry(views[0].transform as RectTransform);

        for (int i = 0; i < views.Count; i++)
        {
            if (views[i] != null)
                yield return views[i].PlayRevealPulse(0.04f * i);
        }

        revealRoutine = null;
    }

    private void EnsureFactsScroll()
    {
        if (factsScroll != null || factsContent == null) return;
        factsScroll = factsContent.GetComponentInParent<ScrollRect>();
    }

    private void ScrollFactsToTop()
    {
        EnsureFactsScroll();
        if (factsScroll != null)
            factsScroll.verticalNormalizedPosition = 1f;
    }

    private void ScrollToEntry(RectTransform entry)
    {
        EnsureFactsScroll();
        if (factsScroll == null || entry == null || factsScroll.content == null) return;

        Canvas.ForceUpdateCanvases();
        float contentHeight = factsScroll.content.rect.height;
        float viewportHeight = factsScroll.viewport != null ? factsScroll.viewport.rect.height : 0f;
        if (contentHeight <= viewportHeight || contentHeight <= 0.01f)
        {
            factsScroll.verticalNormalizedPosition = 1f;
            return;
        }

        float entryY = Mathf.Abs(entry.anchoredPosition.y);
        float norm = 1f - Mathf.Clamp01(entryY / (contentHeight - viewportHeight));
        factsScroll.verticalNormalizedPosition = norm;
    }

    private void UpdateEmptyCoach(int collected, int total, int visibleCount)
    {
        EnsureEmptyCoach();
        EnsureEmptyStatePanel();

        bool showEmpty = (visibleCount <= 0 && total > 0)
                         || (collected <= 0 && total > 0 && leafFilter == LeafFilter.All && string.IsNullOrWhiteSpace(searchQuery));

        if (!showEmpty)
        {
            if (emptyCoachLabel != null) emptyCoachLabel.gameObject.SetActive(false);
            if (emptyStatePanel != null) emptyStatePanel.SetActive(false);
            return;
        }

        string title;
        string body;
        bool offerClearSearch = !string.IsNullOrWhiteSpace(searchQuery);
        bool offerShowAll = leafFilter != LeafFilter.All || offerClearSearch;

        if (offerClearSearch)
        {
            title = "No matching leaves";
            body = $"Nothing in {selectedPack.category} matches “{searchQuery.Trim()}”. Clear search or switch category.";
        }
        else if (leafFilter == LeafFilter.Restored)
        {
            title = "No restored leaves yet";
            body = "Clear a full category on the board to illuminate this archive — or browse SEALED / ALL.";
        }
        else if (leafFilter == LeafFilter.Sealed)
        {
            title = "Nothing sealed";
            body = "This constellation is fully restored. Switch to RESTORED or ALL to reread its leaves.";
        }
        else if (leafFilter == LeafFilter.Unread)
        {
            title = "No unread NEW leaves";
            body = "Restore a category in play, or open recently restored leaves before they mark as seen.";
        }
        else
        {
            title = "Archive still dark";
            body = "No leaves restored yet — clear a full category on the board to illuminate this constellation.";
            offerShowAll = false;
        }

        if (emptyCoachLabel != null)
        {
            emptyCoachLabel.gameObject.SetActive(true);
            emptyCoachLabel.text = $"{title} — {body}";
        }

        if (emptyStatePanel != null)
        {
            emptyStatePanel.SetActive(true);
            if (emptyStateTitle != null) emptyStateTitle.text = title;
            if (emptyStateBody != null) emptyStateBody.text = body;
            if (emptyClearSearchButton != null)
                emptyClearSearchButton.gameObject.SetActive(offerClearSearch);
            if (emptyShowAllButton != null)
                emptyShowAllButton.gameObject.SetActive(offerShowAll);
        }
    }

    private void EnsureCategoryBlurbLabel()
    {
        if (categoryBlurbLabel != null || categoryTitleText == null) return;
        Transform parent = categoryTitleText.transform.parent;
        if (parent == null) return;

        Transform existing = parent.Find("AtlasCategoryBlurb");
        GameObject go = existing != null ? existing.gameObject : null;
        if (go == null)
        {
            go = new GameObject("AtlasCategoryBlurb", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            RectTransform titleRt = categoryTitleText.rectTransform;
            rt.anchorMin = titleRt.anchorMin;
            rt.anchorMax = titleRt.anchorMax;
            rt.pivot = titleRt.pivot;
            rt.sizeDelta = new Vector2(Mathf.Max(320f, titleRt.sizeDelta.x), 36f);
            rt.anchoredPosition = titleRt.anchoredPosition + new Vector2(0f, -30f);
        }

        categoryBlurbLabel = go.GetComponent<TextMeshProUGUI>();
        categoryBlurbLabel.fontSize = 15f;
        categoryBlurbLabel.fontStyle = FontStyles.Italic;
        categoryBlurbLabel.enableWordWrapping = true;
        categoryBlurbLabel.alignment = TextAlignmentOptions.Left;
        categoryBlurbLabel.raycastTarget = false;
    }

    private void EnsureEmptyCoach()
    {
        if (emptyCoachLabel != null || progressText == null) return;

        Transform parent = progressText.transform.parent;
        if (parent == null) return;

        Transform existing = parent.Find("AtlasEmptyCoach");
        GameObject go;
        if (existing != null) go = existing.gameObject;
        else
        {
            go = new GameObject("AtlasEmptyCoach", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            RectTransform progressRt = progressText.rectTransform;
            rt.anchorMin = progressRt.anchorMin;
            rt.anchorMax = progressRt.anchorMax;
            rt.pivot = progressRt.pivot;
            rt.sizeDelta = new Vector2(Mathf.Max(280f, progressRt.sizeDelta.x), 40f);
            rt.anchoredPosition = progressRt.anchoredPosition + new Vector2(0f, -28f);
        }

        emptyCoachLabel = go.GetComponent<TextMeshProUGUI>();
        emptyCoachLabel.fontSize = 14f;
        emptyCoachLabel.color = new Color(0.72f, 0.78f, 0.9f, 0.85f);
        emptyCoachLabel.alignment = TextAlignmentOptions.Left;
        emptyCoachLabel.enableWordWrapping = true;
        emptyCoachLabel.raycastTarget = false;
    }

    private void EnsureEmptyStatePanel()
    {
        if (factsContent == null) return;
        if (emptyStatePanel != null) return;

        Transform existing = factsContent.Find("AtlasEmptyState");
        GameObject go = existing != null ? existing.gameObject : null;
        if (go == null)
        {
            go = new GameObject("AtlasEmptyState", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(factsContent, false);
        }

        emptyStatePanel = go;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(0f, 160f);

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minHeight = 150f;
        layout.preferredHeight = 160f;
        layout.flexibleWidth = 1f;

        Image bg = go.GetComponent<Image>();
        bg.color = new Color(0.08f, 0.12f, 0.2f, 0.55f);
        bg.raycastTarget = false;

        emptyStateTitle = EnsureChildLabel(go.transform, "Title", new Vector2(0.06f, 0.58f), new Vector2(0.94f, 0.92f), 20f, FontStyles.Bold);
        emptyStateBody = EnsureChildLabel(go.transform, "Body", new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.58f), 15f, FontStyles.Normal);
        emptyStateBody.color = new Color(0.78f, 0.84f, 0.95f, 0.95f);

        emptyClearSearchButton = EnsureEmptyActionButton(go.transform, "ClearSearchBtn", new Vector2(0.08f, 0.06f), new Vector2(0.46f, 0.24f), "Clear search", ClearSearchAndRefresh);
        emptyShowAllButton = EnsureEmptyActionButton(go.transform, "ShowAllBtn", new Vector2(0.54f, 0.06f), new Vector2(0.92f, 0.24f), "Show ALL", () => SetLeafFilter(LeafFilter.All));
        emptyStatePanel.SetActive(false);
    }

    private static TextMeshProUGUI EnsureChildLabel(Transform parent, string name, Vector2 min, Vector2 max, float size, FontStyles style)
    {
        Transform existing = parent.Find(name);
        GameObject go = existing != null ? existing.gameObject : null;
        if (go == null)
        {
            go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
        }

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.enableWordWrapping = true;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button EnsureEmptyActionButton(Transform parent, string name, Vector2 min, Vector2 max, string label, UnityEngine.Events.UnityAction action)
    {
        Transform existing = parent.Find(name);
        GameObject go = existing != null ? existing.gameObject : null;
        if (go == null)
        {
            go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
        }

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = go.GetComponent<Image>();
        img.color = new Color(0.35f, 0.55f, 0.95f, 0.55f);
        Button btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.ColorTint;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);

        Transform labelT = go.transform.Find("Label");
        GameObject labelGo = labelT != null ? labelT.gameObject : null;
        if (labelGo == null)
        {
            labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(go.transform, false);
        }
        RectTransform lrt = labelGo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = labelGo.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 14f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return btn;
    }

    private void ClearSearchAndRefresh()
    {
        searchQuery = string.Empty;
        if (searchField != null) searchField.SetTextWithoutNotify(string.Empty);
        RefreshDetailView(animateNew: false);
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
