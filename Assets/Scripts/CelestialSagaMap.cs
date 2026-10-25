using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class CelestialSagaMap : MonoBehaviour
{
    [Header("Components")]
    public RectTransform content;
    public TextMeshProUGUI constellationTitle;
    public TextMeshProUGUI focusedLevelSubtitle;
    public Button nextButton;
    public Button prevButton;
    public Button chestButton;
    public TextMeshProUGUI chestLabel;
    public Button continueButton;
    public TextMeshProUGUI continueLabel;

    [Header("Constellation Strip")]
    public RectTransform constellationStrip;
    public ScrollRect constellationScroll;

    [Header("Prefabs")]
    public GameObject levelNodePrefab;
    public GameObject linePrefab; // unused for UI path lines (prefab is a world LineRenderer)

    [Header("Pagination Settings")]
    public int levelsPerPage = 10;
    public string[] constellationNames;
    private int currentPage = 0;
    public TextMeshProUGUI progressLabel;

    [Header("Layout Settings")]
    public float pathWidth = 720f;
    public float pathAmplitude = 110f;
    public Vector2 centerOffset = new Vector2(0, 20f);

    private SolitaireLevelManager levelManager;
    private MainMenuManager mainMenuManager;
    private ProgressionManager cachedProg;

    private readonly List<LevelNodeView> activeNodes = new List<LevelNodeView>();
    private readonly List<LineView> activeLines = new List<LineView>();
    private readonly List<Button> stripChips = new List<Button>();

    private Coroutine pageAppearRoutine;
    private int continueTargetIndex;

    private void Awake()
    {
        levelManager = Object.FindAnyObjectByType<SolitaireLevelManager>();
        mainMenuManager = Object.FindAnyObjectByType<MainMenuManager>();
        cachedProg = ProgressionManager.Instance;

        if (constellationNames == null || constellationNames.Length == 0)
            constellationNames = CampaignLevelGenerator.ConstellationNames;

        if (nextButton != null) nextButton.onClick.AddListener(NextPage);
        if (prevButton != null) prevButton.onClick.AddListener(PreviousPage);

        EnsureChestUi();
        EnsureContinueUi();
        EnsureConstellationStrip();
        EnsureFocusedSubtitle();

        if (chestButton != null)
        {
            chestButton.onClick.RemoveAllListeners();
            chestButton.onClick.AddListener(ClaimCurrentChest);
        }
        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(OnContinuePressed);
        }
    }

    public void InitializeSagaMap()
    {
        if (levelManager == null) levelManager = Object.FindAnyObjectByType<SolitaireLevelManager>();
        if (mainMenuManager == null) mainMenuManager = Object.FindAnyObjectByType<MainMenuManager>();

        if (cachedProg == null)
        {
            cachedProg = ProgressionManager.Instance;
            if (cachedProg == null) cachedProg = Object.FindAnyObjectByType<ProgressionManager>();
        }

        continueTargetIndex = FindContinueLevelIndex();
        currentPage = continueTargetIndex / levelsPerPage;

        EnsureConstellationStrip();
        RebuildConstellationStrip();
        UpdatePage();
    }

    public void NextPage()
    {
        int maxPage = GetMaxPage();
        if (currentPage >= maxPage) return;

        if (CanAdvanceFromPage(currentPage))
        {
            currentPage++;
            UpdatePage();
        }
        else
        {
            RewardToast.Show("Beat this constellation's Boss to continue.");
        }
    }

    public void PreviousPage()
    {
        if (currentPage > 0)
        {
            currentPage--;
            UpdatePage();
        }
    }

    private void UpdatePage()
    {
        if (pageAppearRoutine != null)
        {
            StopCoroutine(pageAppearRoutine);
            pageAppearRoutine = null;
        }

        ClearMap();

        int maxPage = GetMaxPage();
        int featured = CampaignLevelGenerator.GetWeeklyFeaturedPage();

        if (constellationTitle != null)
        {
            string cName = GetConstellationName(currentPage);
            if (currentPage == featured) cName += "  ·  Weekly";
            constellationTitle.text = cName;
        }

        if (progressLabel != null)
            progressLabel.text = $"Constellation {currentPage + 1} / {maxPage + 1}";

        if (focusedLevelSubtitle != null)
            focusedLevelSubtitle.text = "";

        RefreshChestUi();
        RefreshContinueUi();
        RefreshStripSelection();

        if (levelManager == null || levelManager.levels == null || content == null)
            return;

        int startIdx = currentPage * levelsPerPage;
        int endIdx = Mathf.Min(startIdx + levelsPerPage, levelManager.levels.Count);
        int count = Mathf.Max(0, endIdx - startIdx);

        List<Vector2> positions = new List<Vector2>(count);
        for (int localIdx = 0; localIdx < count; localIdx++)
        {
            int index = startIdx + localIdx;
            LevelData data = levelManager.levels[index];
            bool isBoss = localIdx == levelsPerPage - 1 || (data != null && data.isBossLevel);
            Vector2 pos = GetPathPosition(localIdx, count);
            // Optional Nebula branch sits off the main sine path.
            if (data != null && data.branchFromIndex >= 0)
                pos += data.branchOffset;
            positions.Add(pos);
            CreateNode(index, pos, isBoss, localIdx);
        }

        // Main path lines skip optional branch node (local 7).
        for (int i = 0; i < positions.Count - 1; i++)
        {
            int fromLocal = i;
            int toLocal = i + 1;
            LevelData toData = levelManager.levels[startIdx + toLocal];
            LevelData fromData = levelManager.levels[startIdx + fromLocal];
            bool toIsBranch = toData != null && toData.branchFromIndex >= 0;
            bool fromIsBranch = fromData != null && fromData.branchFromIndex >= 0;
            if (toIsBranch || fromIsBranch) continue;
            CreateLine(positions[i], positions[i + 1], startIdx + i, startIdx + i + 1);
        }

        // Branch connector: parent → optional Nebula (local 3 → 7).
        for (int localIdx = 0; localIdx < count; localIdx++)
        {
            LevelData data = levelManager.levels[startIdx + localIdx];
            if (data == null || data.branchFromIndex < 0) continue;
            int parentLocal = data.branchFromIndex - startIdx;
            if (parentLocal < 0 || parentLocal >= count) continue;
            CreateLine(positions[parentLocal], positions[localIdx], data.branchFromIndex, startIdx + localIdx);
        }

        // Bridge main path across the branch gap (6 → 8).
        if (count > 8)
            CreateLine(positions[6], positions[8], startIdx + 6, startIdx + 8);

        if (nextButton != null)
            nextButton.interactable = currentPage < maxPage;
        if (prevButton != null)
            prevButton.interactable = currentPage > 0;

        if (isActiveAndEnabled)
            pageAppearRoutine = StartCoroutine(AppearPageRoutine());
    }

    private Vector2 GetPathPosition(int localIdx, int count)
    {
        if (count <= 1) return centerOffset;

        float t = localIdx / (float)(count - 1);
        float x = Mathf.Lerp(-pathWidth * 0.5f, pathWidth * 0.5f, t);
        float y = Mathf.Sin(t * Mathf.PI * 2f) * pathAmplitude * 0.55f
                  + Mathf.Sin(t * Mathf.PI) * pathAmplitude * 0.25f;
        return new Vector2(x, y) + centerOffset;
    }

    private void CreateNode(int index, Vector2 anchoredPos, bool isBoss, int localIdx)
    {
        if (levelNodePrefab == null || content == null) return;

        GameObject go = Instantiate(levelNodePrefab, content);
        LevelNodeView view = go.GetComponent<LevelNodeView>();
        if (view == null) view = go.AddComponent<LevelNodeView>();

        if (view.rectTransform == null)
            view.rectTransform = go.GetComponent<RectTransform>();
        if (view.rectTransform == null) return;

        view.rectTransform.anchoredPosition = anchoredPos;
        view.rectTransform.localScale = Vector3.one * 0.9f;

        bool isUnlocked = cachedProg != null && cachedProg.IsLevelUnlocked(index);
        int stars = cachedProg != null ? cachedProg.GetStars(index) : 0;
        LevelData data = levelManager.levels[index];

        bool isCurrent = isUnlocked && stars == 0;
        bool isNebula = data != null && data.isNebulaNode;
        if (data != null && data.isBossLevel) isBoss = true;

        bool isBranch = data != null && data.branchFromIndex >= 0;
        string shortLabel = isBoss ? "Boss" : (isBranch ? "Side" : $"{localIdx + 1}");
        string fullName = data != null ? data.levelName : $"Level {index + 1}";
        if (isBranch && !string.IsNullOrEmpty(fullName))
            fullName += " (optional)";

        view.SetState(isUnlocked, isCurrent, stars, shortLabel, isNebula, isBoss);
        view.SetFullName(fullName);
        view.SetFocusCallback(name =>
        {
            if (focusedLevelSubtitle != null)
                focusedLevelSubtitle.text = name ?? "";
        });

        if (view.button != null)
        {
            view.button.onClick.RemoveAllListeners();
            int captured = index;
            view.button.onClick.AddListener(() =>
            {
                if (mainMenuManager != null)
                    mainMenuManager.StartLevel(captured);
            });
        }

        activeNodes.Add(view);
    }

    private void CreateLine(Vector2 p1, Vector2 p2, int fromIndex, int toIndex)
    {
        if (content == null) return;

        // Always build a UI Image strip — Assets/Prefabs/ConstellationLine is a world LineRenderer.
        GameObject go = new GameObject("ConstellationLineUI", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(content, false);
        go.transform.SetAsFirstSibling();

        RectTransform rt = go.GetComponent<RectTransform>();
        Image img = go.GetComponent<Image>();
        img.raycastTarget = false;

        LineView lineView = go.AddComponent<LineView>();
        lineView.rectTransform = rt;
        lineView.image = img;

        Vector2 dir = p2 - p1;
        float dist = dir.magnitude;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        rt.anchoredPosition = (p1 + p2) * 0.5f;
        rt.sizeDelta = new Vector2(Mathf.Max(dist, 1f), 8f);
        rt.localRotation = Quaternion.Euler(0, 0, angle);
        rt.localScale = Vector3.one;

        bool isRevealed = cachedProg != null
            && cachedProg.IsLevelUnlocked(fromIndex)
            && cachedProg.IsLevelUnlocked(toIndex);
        img.color = isRevealed
            ? new Color(1f, 1f, 1f, 0.55f)
            : new Color(1f, 1f, 1f, 0.12f);

        activeLines.Add(lineView);
    }

    private IEnumerator AppearPageRoutine()
    {
        float duration = 0.22f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float s = Mathf.Lerp(0.9f, 1f, t);
            for (int i = 0; i < activeNodes.Count; i++)
            {
                if (activeNodes[i] == null) continue;
                // LevelNodeView drives final boss/base scale via its own Update lerp.
                activeNodes[i].transform.localScale = Vector3.one * s;
            }
            yield return null;
        }
        pageAppearRoutine = null;
    }

    private void ClearMap()
    {
        activeNodes.Clear();
        activeLines.Clear();

        if (content == null) return;

        for (int i = content.childCount - 1; i >= 0; i--)
        {
            GameObject child = content.GetChild(i).gameObject;
            if (chestButton != null && child == chestButton.gameObject) continue;
            if (continueButton != null && child == continueButton.gameObject) continue;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }
    }

    private int FindContinueLevelIndex()
    {
        if (levelManager == null || levelManager.levels == null || levelManager.levels.Count == 0)
            return 0;

        int lastMain = 0;
        int firstBranchZero = -1;
        if (cachedProg != null)
        {
            for (int i = 0; i < levelManager.levels.Count; i++)
            {
                LevelData data = levelManager.levels[i];
                bool isBranch = data != null && data.branchFromIndex >= 0;
                if (isBranch)
                {
                    if (cachedProg.IsLevelUnlocked(i) && cachedProg.GetStars(i) == 0 && firstBranchZero < 0)
                        firstBranchZero = i;
                    continue;
                }

                if (!cachedProg.IsLevelUnlocked(i)) break;
                lastMain = i;
                if (cachedProg.GetStars(i) == 0)
                    return i;
            }
            if (firstBranchZero >= 0) return firstBranchZero;
            return lastMain;
        }
        return 0;
    }

    private void EnsureContinueUi()
    {
        if (continueButton != null) return;
        Transform parent = content != null ? content.parent : transform;
        GameObject go = new GameObject("ContinueButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 88f);
        rt.sizeDelta = new Vector2(320f, 58f);
        go.GetComponent<Image>().color = new Color(0.25f, 0.55f, 0.95f, 0.95f);
        continueButton = go.GetComponent<Button>();

        GameObject labelGo = new GameObject("ContinueLabel", typeof(RectTransform));
        labelGo.transform.SetParent(go.transform, false);
        var lrt = labelGo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        continueLabel = labelGo.AddComponent<TextMeshProUGUI>();
        continueLabel.alignment = TextAlignmentOptions.Center;
        continueLabel.fontSize = 26f;
        continueLabel.color = Color.white;
        continueLabel.text = "Continue";
        UiTypography.ApplyTo(continueLabel);
    }

    private void RefreshContinueUi()
    {
        EnsureContinueUi();
        continueTargetIndex = FindContinueLevelIndex();
        if (continueButton == null) return;

        continueButton.gameObject.SetActive(true);
        if (continueLabel != null)
        {
            int local = (continueTargetIndex % levelsPerPage) + 1;
            bool boss = local == levelsPerPage
                || (levelManager != null
                    && continueTargetIndex < levelManager.levels.Count
                    && levelManager.levels[continueTargetIndex] != null
                    && levelManager.levels[continueTargetIndex].isBossLevel);
            string levelBit = boss ? "Boss" : $"Level {local}";
            string cName = GetConstellationName(continueTargetIndex / levelsPerPage);
            continueLabel.text = $"Continue · {cName} · {levelBit}";
        }
    }

    private void OnContinuePressed()
    {
        continueTargetIndex = FindContinueLevelIndex();
        int page = continueTargetIndex / levelsPerPage;
        if (page != currentPage)
        {
            currentPage = page;
            UpdatePage();
        }
        if (mainMenuManager != null)
            mainMenuManager.StartLevel(continueTargetIndex);
    }

    private void EnsureFocusedSubtitle()
    {
        if (focusedLevelSubtitle != null) return;
        if (constellationTitle == null) return;

        GameObject go = new GameObject("FocusedLevelSubtitle", typeof(RectTransform));
        go.transform.SetParent(constellationTitle.transform.parent, false);
        var rt = go.GetComponent<RectTransform>();
        var titleRt = constellationTitle.rectTransform;
        rt.anchorMin = titleRt.anchorMin;
        rt.anchorMax = titleRt.anchorMax;
        rt.pivot = titleRt.pivot;
        rt.anchoredPosition = titleRt.anchoredPosition + new Vector2(0f, -36f);
        rt.sizeDelta = new Vector2(titleRt.sizeDelta.x, 32f);
        focusedLevelSubtitle = go.AddComponent<TextMeshProUGUI>();
        focusedLevelSubtitle.alignment = TextAlignmentOptions.Center;
        focusedLevelSubtitle.fontSize = 20f;
        focusedLevelSubtitle.color = new Color(0.85f, 0.9f, 1f, 0.85f);
        focusedLevelSubtitle.text = "";
    }

    private void EnsureConstellationStrip()
    {
        if (constellationStrip != null) return;
        Transform parent = content != null ? content.parent : transform;

        GameObject scrollGo = new GameObject("ConstellationScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollGo.transform.SetParent(parent, false);
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = new Vector2(0f, 1f);
        scrollRt.anchorMax = new Vector2(1f, 1f);
        scrollRt.pivot = new Vector2(0.5f, 1f);
        scrollRt.anchoredPosition = new Vector2(0f, -12f);
        scrollRt.sizeDelta = new Vector2(-40f, 56f);
        var scrollImg = scrollGo.GetComponent<Image>();
        scrollImg.color = new Color(0.05f, 0.07f, 0.12f, 0.55f);
        scrollImg.raycastTarget = true;
        constellationScroll = scrollGo.GetComponent<ScrollRect>();
        constellationScroll.horizontal = true;
        constellationScroll.vertical = false;
        constellationScroll.movementType = ScrollRect.MovementType.Clamped;

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
        viewport.transform.SetParent(scrollGo.transform, false);
        var vpRt = viewport.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = new Vector2(8f, 4f);
        vpRt.offsetMax = new Vector2(-8f, -4f);

        GameObject contentGo = new GameObject("StripContent", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        contentGo.transform.SetParent(viewport.transform, false);
        constellationStrip = contentGo.GetComponent<RectTransform>();
        constellationStrip.anchorMin = new Vector2(0f, 0f);
        constellationStrip.anchorMax = new Vector2(0f, 1f);
        constellationStrip.pivot = new Vector2(0f, 0.5f);
        constellationStrip.anchoredPosition = Vector2.zero;
        constellationStrip.sizeDelta = Vector2.zero;

        var layout = contentGo.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        layout.padding = new RectOffset(4, 4, 0, 0);

        var fitter = contentGo.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        constellationScroll.viewport = vpRt;
        constellationScroll.content = constellationStrip;
    }

    private void RebuildConstellationStrip()
    {
        EnsureConstellationStrip();
        if (constellationStrip == null || levelManager == null || levelManager.levels == null) return;

        for (int i = constellationStrip.childCount - 1; i >= 0; i--)
        {
            var child = constellationStrip.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }
        stripChips.Clear();

        int maxPage = GetMaxPage();
        int featured = CampaignLevelGenerator.GetWeeklyFeaturedPage();

        for (int page = 0; page <= maxPage; page++)
        {
            bool reachable = IsPageReachable(page);
            GameObject chip = new GameObject($"Chip_{page}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            chip.transform.SetParent(constellationStrip, false);
            var le = chip.GetComponent<LayoutElement>();
            le.preferredWidth = 80f;
            le.minWidth = 72f;
            le.preferredHeight = 48f;

            var img = chip.GetComponent<Image>();
            img.color = reachable
                ? new Color(0.18f, 0.28f, 0.45f, 0.95f)
                : new Color(0.12f, 0.12f, 0.16f, 0.7f);

            var btn = chip.GetComponent<Button>();
            btn.interactable = reachable;
            int captured = page;
            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayUIClick();
                JumpToPage(captured);
            });

            GameObject labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(chip.transform, false);
            var lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            var tmp = labelGo.AddComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 18f;
            tmp.color = reachable ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            string mark = page == featured ? "★" : "";
            tmp.text = $"C{page + 1}{mark}";
            UiTypography.ApplyTo(tmp);

            stripChips.Add(btn);
        }

        RefreshStripSelection();
        ScrollStripToCurrent();
    }

    private void RefreshStripSelection()
    {
        int featured = CampaignLevelGenerator.GetWeeklyFeaturedPage();
        for (int i = 0; i < stripChips.Count; i++)
        {
            if (stripChips[i] == null) continue;
            var img = stripChips[i].GetComponent<Image>();
            if (img == null) continue;
            bool reachable = IsPageReachable(i);
            if (!reachable)
            {
                img.color = new Color(0.12f, 0.12f, 0.16f, 0.7f);
                continue;
            }
            if (i == currentPage)
                img.color = new Color(0.35f, 0.55f, 0.95f, 1f);
            else if (i == featured)
                img.color = new Color(0.55f, 0.4f, 0.15f, 0.95f);
            else
                img.color = new Color(0.18f, 0.28f, 0.45f, 0.95f);
        }
    }

    private void ScrollStripToCurrent()
    {
        if (constellationScroll == null || constellationStrip == null) return;
        if (stripChips.Count <= 1) return;
        float t = currentPage / (float)(stripChips.Count - 1);
        constellationScroll.horizontalNormalizedPosition = Mathf.Clamp01(t);
    }

    private void JumpToPage(int page)
    {
        if (!IsPageReachable(page))
        {
            RewardToast.Show("Beat this constellation's Boss to continue.");
            return;
        }
        currentPage = page;
        UpdatePage();
        ScrollStripToCurrent();
    }

    private bool IsPageReachable(int page)
    {
        if (page <= 0) return true;
        if (cachedProg != null && cachedProg.unlockAllLevels) return true;
        int prevBoss = (page - 1) * levelsPerPage + (levelsPerPage - 1);
        return cachedProg != null && cachedProg.GetStars(prevBoss) > 0;
    }

    private bool CanAdvanceFromPage(int page)
    {
        if (cachedProg != null && cachedProg.unlockAllLevels) return true;
        int bossIndex = page * levelsPerPage + (levelsPerPage - 1);
        return cachedProg != null && cachedProg.GetStars(bossIndex) > 0;
    }

    private int GetMaxPage()
    {
        if (levelManager == null || levelManager.levels == null || levelManager.levels.Count == 0)
            return 0;
        return (levelManager.levels.Count - 1) / levelsPerPage;
    }

    private string GetConstellationName(int page)
    {
        if (constellationNames != null && page >= 0 && page < constellationNames.Length)
            return constellationNames[page];
        return $"Constellation {page + 1}";
    }

    private void EnsureChestUi()
    {
        if (chestButton != null) return;
        Transform parent = content != null ? content.parent : transform;
        GameObject go = new GameObject("ConstellationChestButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 24f);
        rt.sizeDelta = new Vector2(280f, 52f);
        go.GetComponent<Image>().color = new Color(0.85f, 0.65f, 0.2f, 0.95f);
        chestButton = go.GetComponent<Button>();

        GameObject labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(go.transform, false);
        var lrt = labelGo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        chestLabel = labelGo.AddComponent<TextMeshProUGUI>();
        chestLabel.alignment = TextAlignmentOptions.Center;
        chestLabel.fontSize = 24f;
        chestLabel.color = Color.white;
        chestLabel.text = "Claim Chest (+40★)";
        go.SetActive(false);
    }

    private void RefreshChestUi()
    {
        EnsureChestUi();
        if (chestButton == null || cachedProg == null) return;

        bool complete = cachedProg.IsConstellationComplete(currentPage);
        bool claimed = cachedProg.HasClaimedConstellationChest(currentPage);

        if (!complete)
        {
            chestButton.gameObject.SetActive(false);
            return;
        }

        chestButton.gameObject.SetActive(true);
        if (claimed)
        {
            chestButton.interactable = false;
            if (chestLabel != null) chestLabel.text = "Chest Claimed";
        }
        else
        {
            chestButton.interactable = true;
            if (chestLabel != null) chestLabel.text = "Claim Chest (+40★)";
        }
    }

    private void ClaimCurrentChest()
    {
        if (cachedProg == null) return;
        if (cachedProg.TryClaimConstellationChest(currentPage))
            RefreshChestUi();
    }
}
