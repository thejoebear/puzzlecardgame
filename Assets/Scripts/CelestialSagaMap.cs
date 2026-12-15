using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public class CelestialSagaMap : MonoBehaviour
{
    [Header("Components")]
    public RectTransform content;
    public TextMeshProUGUI constellationTitle;
    public Button nextButton;
    public Button prevButton;

    [Header("Prefabs")]
    public GameObject levelNodePrefab;
    public GameObject linePrefab;

    [Header("Pagination Settings")]
    public int levelsPerPage = 10;
    public string[] constellationNames = new string[] { "The Silver Veil", "Glow of the Ancients", "The Celestial Forge", "Obsidian Expanse", "Nebula's Whisper" };
    private int currentPage = 0;

    [Header("Layout Settings")]
    public float nodeSpacing = 464f;
    public Vector2 centerOffset = new Vector2(0, -2f);
    [Tooltip("Minimum gap between node centers as a fraction of the shorter ellipse radius.")]
    public float minNodeClearance = 0.5f;
    public float landscapeWiden = 2.66f;
    public float portraitWiden = 1.82f;
    public float edgeMargin = 62f;

    private SolitaireLevelManager levelManager;
    private MainMenuManager mainMenuManager;
    private ProgressionManager cachedProg;

    private List<LevelNodeView> activeNodes = new List<LevelNodeView>();
    private List<LineView> activeLines = new List<LineView>();
    private Vector2 lastLayoutSize;
    private int lastOrientationSign;
    private float nextRelayoutAllowed;
    private int lastToastedPage = -1;

    private void Awake()
    {
        levelManager = Object.FindAnyObjectByType<SolitaireLevelManager>();
        mainMenuManager = Object.FindAnyObjectByType<MainMenuManager>();
        cachedProg = ProgressionManager.Instance;

        if (nextButton != null) nextButton.onClick.AddListener(NextPage);
        if (prevButton != null) prevButton.onClick.AddListener(PreviousPage);
    }

    private void OnEnable()
    {
        lastLayoutSize = Vector2.zero;
        lastOrientationSign = 0;
    }

    private void Update()
    {
        if (!isActiveAndEnabled || content == null) return;
        if (activeNodes.Count == 0) return;
        if (Time.unscaledTime < nextRelayoutAllowed) return;

        Vector2 size = GetViewportSize();
        int orient = size.x >= size.y ? 1 : -1;
        if (Vector2.Distance(size, lastLayoutSize) > 8f || orient != lastOrientationSign)
        {
            nextRelayoutAllowed = Time.unscaledTime + 0.2f;
            UpdatePage();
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

        if (levelManager == null || levelManager.levels == null || levelsPerPage <= 0) return;

        // Determine current page based on progress
        int lastUnlocked = 0;
        if (cachedProg != null && levelManager != null)
        {
            for (int i = 0; i < levelManager.levels.Count; i++)
            {
                if (cachedProg.IsLevelUnlocked(i)) lastUnlocked = i;
            }
        }
        currentPage = lastUnlocked / levelsPerPage;

        UpdatePage();
    }

    public void NextPage()
    {
        int maxPage = (levelManager.levels.Count - 1) / levelsPerPage;
        if (currentPage < maxPage)
        {
            int bossIndex = (currentPage * levelsPerPage) + 9;
            if (cachedProg != null && (cachedProg.GetStars(bossIndex) > 0 || cachedProg.unlockAllLevels))
            {
                currentPage++;
                UpdatePage();
            }
            else
            {
                PlayFeedbackToast.Ensure()?.Show("Beat this constellation's centre boss to open the next map page.");
                ShipLog.Info("Complete the Boss level to unlock the next constellation!");
            }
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
        ClearMap();

        if (levelManager == null || levelManager.levels == null) return;

        Vector2 viewport = GetViewportSize();
        lastLayoutSize = viewport;
        lastOrientationSign = viewport.x >= viewport.y ? 1 : -1;

        // Keep map content sized to the viewport so the ellipse stays framed (no huge empty scroll plane)
        if (content != null)
        {
            content.anchorMin = new Vector2(0.5f, 0.5f);
            content.anchorMax = new Vector2(0.5f, 0.5f);
            content.pivot = new Vector2(0.5f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(Mathf.Max(400f, viewport.x), Mathf.Max(320f, viewport.y));
        }

        var scroll = GetComponent<ScrollRect>();
        if (scroll != null)
        {
            scroll.horizontal = false;
            scroll.vertical = false;
            scroll.normalizedPosition = new Vector2(0.5f, 0.5f);
        }

        int startIdx = currentPage * levelsPerPage;
        int endIdx = Mathf.Min(startIdx + levelsPerPage, levelManager.levels.Count);
        int count = endIdx - startIdx;
        if (count <= 0) return;

        if (constellationTitle != null)
        {
            string cName = (currentPage < constellationNames.Length) ? constellationNames[currentPage] : $"Constellation {currentPage + 1}";
            // Hierarchy: constellation name + quiet level span (less chrome clutter than separate HUD)
            constellationTitle.text = $"{cName}\n<size=70%>Levels {startIdx + 1}–{endIdx}</size>";
            bool landscape = viewport.x >= viewport.y;
            constellationTitle.fontSize = landscape ? 34f : 42f;
            constellationTitle.enableWordWrapping = true;
            constellationTitle.overflowMode = TextOverflowModes.Overflow;
            RectTransform titleRt = constellationTitle.rectTransform;
            if (titleRt != null)
            {
                titleRt.sizeDelta = new Vector2(landscape ? 840f : 700f, landscape ? 68f : 90f);
                titleRt.anchoredPosition = new Vector2(0f, landscape ? -12f : -22f);
            }
            StartCoroutine(FadeInTitle(constellationTitle));
            if (lastToastedPage != currentPage)
            {
                lastToastedPage = currentPage;
                string toastName = (currentPage < constellationNames.Length)
                    ? constellationNames[currentPage]
                    : $"Constellation {currentPage + 1}";
                PlayFeedbackToast.Ensure()?.Show(toastName, 1.85f);
            }
        }

        List<Vector2> positions = BuildConstellationPositions(count, viewport);

        for (int i = 0; i < count; i++)
        {
            bool isBoss = (i == count - 1) && count == levelsPerPage;
            CreateNode(startIdx + i, positions[i], isBoss);
        }

        // Path: sequential ring, then last ring node into boss (fade in after nodes assemble)
        for (int i = 0; i < count - 1; i++)
        {
            bool intoBoss = (i == count - 2) && count == levelsPerPage;
            LineView line = CreateLine(positions[i], positions[i + 1], startIdx + i, startIdx + i + 1, intoBoss);
            if (line != null)
                StartCoroutine(FadeInLine(line, 0.08f + i * 0.028f));
        }

        bool landscape = viewport.x >= viewport.y;
        float corner = landscape ? 42f : 62f;
        // Keep Back above the home indicator in landscape
        Transform back = transform.Find("BackButton")
            ?? (content != null ? content.root.Find("BackButton") : null);
        if (back == null)
        {
            var go = GameObject.Find("BackButton");
            if (go != null) back = go.transform;
        }
        if (back is RectTransform backRt && backRt.anchorMin.y < 0.2f)
            backRt.anchoredPosition = new Vector2(backRt.anchoredPosition.x, landscape ? 32f : 44f);

        if (nextButton != null)
        {
            int bossIndex = (currentPage * levelsPerPage) + 9;
            bool unlocked = (cachedProg != null && (cachedProg.GetStars(bossIndex) > 0 || cachedProg.unlockAllLevels));
            bool canNext = unlocked && (currentPage < (levelManager.levels.Count - 1) / levelsPerPage);
            nextButton.interactable = canNext;
            var nextJuice = nextButton.GetComponent<UIButtonJuice>();
            if (nextJuice == null) nextJuice = nextButton.gameObject.AddComponent<UIButtonJuice>();
            nextJuice.pulseScaleAmount = 0.43f;
            nextJuice.pulseSpeed = 6.1f;
            nextJuice.SetPulse(canNext);
            RectTransform nrt = nextButton.transform as RectTransform;
            if (nrt != null) nrt.anchoredPosition = new Vector2(-corner, corner);
        }
        if (prevButton != null)
        {
            prevButton.interactable = currentPage > 0;
            var prevJuice = prevButton.GetComponent<UIButtonJuice>();
            if (prevJuice != null) prevJuice.SetPulse(false);
            RectTransform prt = prevButton.transform as RectTransform;
            if (prt != null) prt.anchoredPosition = new Vector2(corner, corner);
        }
    }

    private List<Vector2> BuildConstellationPositions(int count, Vector2 viewport)
    {
        var positions = new List<Vector2>(count);
        bool landscape = viewport.x >= viewport.y;

        // Landscape phones: less chrome tax so the ellipse doesn't squash into the boss
        float titleTax = landscape ? 6f : 34f;
        float margin = landscape ? Mathf.Max(28f, edgeMargin * 0.45f) : edgeMargin;
        float usableW = Mathf.Max(280f, viewport.x - margin * 2f);
        float usableH = Mathf.Max(240f, viewport.y - margin * 2f - titleTax);

        float widen = landscape ? landscapeWiden : portraitWiden;
        float radiusX = Mathf.Min(nodeSpacing * widen, usableW * 0.49f);
        float radiusY = Mathf.Min(nodeSpacing * (landscape ? 0.96f : 1.08f), usableH * (landscape ? 0.52f : 0.48f));

        // Keep nodes from stacking when the ellipse is tight
        float clearance = landscape ? Mathf.Max(minNodeClearance, 0.5f) : minNodeClearance;
        float minGap = Mathf.Min(radiusX, radiusY) * clearance;
        if (count > 2)
        {
            float chord = 2f * Mathf.PI * ((radiusX + radiusY) * 0.5f) / Mathf.Max(1, count - 1);
            if (chord < minGap && minGap > 1f)
            {
                float grow = minGap / chord;
                radiusX = Mathf.Min(radiusX * grow, usableW * 0.52f);
                radiusY = Mathf.Min(radiusY * grow, usableH * (landscape ? 0.51f : 0.48f));
            }
        }

        int ringCount = (count == levelsPerPage) ? count - 1 : count;
        for (int localIdx = 0; localIdx < count; localIdx++)
        {
            bool isBoss = (localIdx == count - 1) && count == levelsPerPage;
            if (isBoss)
            {
                positions.Add(centerOffset);
                continue;
            }

            // Clockwise from top; slight radial stagger so adjacent labels don't collide
            float t = ringCount <= 1 ? 0f : (float)localIdx / ringCount;
            float angle = (-Mathf.PI * 0.5f) + t * (2f * Mathf.PI);
            float stagger = 1f + (localIdx % 2 == 0 ? 0.075f : -0.06f);
            Vector2 pos = new Vector2(
                Mathf.Cos(angle) * radiusX * stagger,
                Mathf.Sin(angle) * radiusY * stagger
            ) + centerOffset;
            positions.Add(pos);
        }

        return positions;
    }

    private Vector2 GetViewportSize()
    {
        RectTransform host = content != null && content.parent is RectTransform parentRt
            ? parentRt
            : content;
        if (host == null) return new Vector2(Screen.width, Screen.height);

        Vector2 size = host.rect.size;
        if (size.x < 8f || size.y < 8f)
            size = new Vector2(Screen.width, Screen.height);
        return size;
    }

    private void CreateNode(int index, Vector2 anchoredPos, bool isBoss)
    {
        if (levelNodePrefab == null || content == null) return;

        GameObject go = Instantiate(levelNodePrefab, content);
        LevelNodeView view = go.GetComponent<LevelNodeView>();
        if (view == null) view = go.AddComponent<LevelNodeView>();

        // Positions already include centerOffset from layout — do not add again
        if (view.rectTransform != null)
            view.rectTransform.anchoredPosition = anchoredPos;

        bool isUnlocked = cachedProg != null && cachedProg.IsLevelUnlocked(index);
        int stars = cachedProg != null ? cachedProg.GetStars(index) : 0;
        LevelData data = (levelManager.levels != null && index >= 0 && index < levelManager.levels.Count)
            ? levelManager.levels[index]
            : null;

        bool isCurrent = isUnlocked && stars == 0;
        bool isNebula = data != null && data.isNebulaNode;

        string nodeLabel = BuildReadableLabel(index, data, isUnlocked, isCurrent, isBoss, stars);
        view.SetState(isUnlocked, isCurrent, stars, nodeLabel, isNebula, isBoss);

        // Hierarchy: current + boss read larger; completed quieter; landscape slightly tighter
        if (view.rectTransform != null)
        {
            bool landscape = lastOrientationSign >= 0;
            float boss = landscape ? 236f : 246f;
            float current = landscape ? 222f : 232f;
            float rest = landscape ? 186f : 196f;
            float size = isBoss ? boss : (isCurrent ? current : rest);
            view.rectTransform.sizeDelta = new Vector2(size, size);
        }

        // Soft staggered appear — uses LevelNodeView scale lerp (no fight)
        view.PlayAppear(activeNodes.Count * 0.02f);

        if (view.button != null && mainMenuManager != null)
        {
            view.button.onClick.RemoveAllListeners();
            int captured = index;
            view.button.onClick.AddListener(() => mainMenuManager.StartLevel(captured));
        }

        activeNodes.Add(view);
    }

    private LineView CreateLine(Vector2 p1, Vector2 p2, int fromIndex, int toIndex, bool intoBoss)
    {
        GameObject lineGo = Instantiate(linePrefab, content);
        LineView lineView = lineGo.GetComponent<LineView>();
        if (lineView == null) lineView = lineGo.AddComponent<LineView>();

        lineView.transform.SetAsFirstSibling();

        Vector2 dir = p2 - p1;
        float dist = dir.magnitude;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        // Stop short of node centers so lines don't eat stars
        bool landscape = lastOrientationSign >= 0;
        float trim = intoBoss ? (landscape ? 54f : 58f) : (landscape ? 46f : 50f);
        float drawDist = Mathf.Max(12f, dist - trim);

        lineView.rectTransform.anchoredPosition = (p1 + p2) * 0.5f;
        bool isRevealed = cachedProg != null && cachedProg.IsLevelUnlocked(fromIndex) && cachedProg.IsLevelUnlocked(toIndex);
        bool leadsToCurrent = cachedProg != null && cachedProg.IsLevelUnlocked(toIndex) && cachedProg.GetStars(toIndex) == 0;
        float thickness = intoBoss
            ? (landscape ? 10.5f : 11f)
            : (leadsToCurrent ? (landscape ? 10.5f : 11f) : (landscape ? 7.5f : 8f));
        lineView.rectTransform.sizeDelta = new Vector2(drawDist, thickness);
        lineView.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);

        if (lineView.image != null)
        {
            Color rgb;
            float targetA;
            if (isRevealed && leadsToCurrent)
            {
                rgb = new Color(0.8f, 0.98f, 1f, 1f);
                targetA = 1f;
            }
            else if (isRevealed)
            {
                rgb = new Color(0.7f, 0.85f, 1f, 1f);
                targetA = 0.52f;
            }
            else
            {
                rgb = new Color(1f, 1f, 1f, 1f);
                targetA = 0.1f;
            }
            rgb.a = 0f;
            lineView.image.color = rgb;
            pendingLineAlphas[lineView] = targetA;
            if (leadsToCurrent && isRevealed)
                StartCoroutine(PulseCurrentPath(lineView, targetA));
        }

        activeLines.Add(lineView);
        return lineView;
    }

    private readonly Dictionary<LineView, float> pendingLineAlphas = new Dictionary<LineView, float>();

    private System.Collections.IEnumerator FadeInTitle(TextMeshProUGUI title)
    {
        if (title == null) yield break;
        Color c = title.color;
        c.a = 0f;
        title.color = c;
        float elapsed = 0f;
        while (elapsed < 0.22f && title != null)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Clamp01(elapsed / 0.22f);
            title.color = c;
            yield return null;
        }
        if (title != null)
        {
            c.a = 1f;
            title.color = c;
        }
    }

    private System.Collections.IEnumerator PulseCurrentPath(LineView line, float baseAlpha)
    {
        // Wait for fade-in, then soft pulse so the path to the current node stays findable
        yield return new WaitForSeconds(0.24f);
        while (line != null && line.image != null && line.gameObject.activeInHierarchy)
        {
            float t = Mathf.PingPong(Time.time * 1.95f, 1f);
            Color c = line.image.color;
            c.a = Mathf.Lerp(baseAlpha * 0.3f, Mathf.Min(1f, baseAlpha + 0.34f), t);
            line.image.color = c;
            yield return null;
        }
    }

    private System.Collections.IEnumerator FadeInLine(LineView line, float delay)
    {
        if (line == null) yield break;
        if (delay > 0f) yield return new WaitForSeconds(delay);
        if (line == null || line.image == null) yield break;

        float targetA = 0.45f;
        if (pendingLineAlphas.TryGetValue(line, out float stored))
        {
            targetA = stored;
            pendingLineAlphas.Remove(line);
        }

        Color c = line.image.color;
        float elapsed = 0f;
        float duration = 0.24f;
        while (elapsed < duration && line != null && line.image != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            c.a = Mathf.Lerp(0f, targetA, t);
            line.image.color = c;
            yield return null;
        }
        if (line != null && line.image != null)
        {
            c.a = targetA;
            line.image.color = c;
        }
    }

    private void ClearMap()
    {
        StopAllCoroutines();
        pendingLineAlphas.Clear();
        if (content != null)
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject child = content.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }
        activeNodes.Clear();
        activeLines.Clear();
    }

    private static string BuildReadableLabel(int index, LevelData data, bool isUnlocked, bool isCurrent, bool isBoss, int stars)
    {
        if (!isUnlocked) return "???";

        string shortName = ShortLevelName(data != null ? data.levelName : $"Level {index + 1}");
        if (isBoss)
        {
            if (string.IsNullOrEmpty(shortName) || shortName == "Boss") return "Boss";
            return $"Boss\n{shortName}";
        }

        // Declutter: completed nodes show number; current gets modifier hint
        if (isCurrent)
        {
            string mods = BuildModifierSuffix(data);
            if (!string.IsNullOrEmpty(mods))
                return $"{shortName}\n{mods}";
            return shortName;
        }

        if (stars > 0)
        {
            if (stars >= 3) return $"{index + 1} ★★★";
            if (stars == 2) return $"{index + 1} ★★";
            return $"{index + 1} ★";
        }

        return shortName;
    }

    private static string ShortLevelName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "Level";
        int colon = name.IndexOf(':');
        if (colon > 0 && colon < name.Length - 1)
            return name.Substring(colon + 1).Trim();
        return name;
    }

    private static string BuildModifierSuffix(LevelData data)
    {
        if (data == null) return "";
        var bits = new List<string>();
        if (data.isNebulaNode) bits.Add("nebula");
        if (data.lockedFoundationSlots > 0) bits.Add($"lock{data.lockedFoundationSlots}");
        if (data.tableauCapacity > 0) bits.Add($"cap{data.tableauCapacity}");
        if (data.useMysteryCards) bits.Add("mystery");
        if (data.useAnomalies) bits.Add("anomaly");
        if (data.foundationSlots == 0) bits.Add("void");
        // Cap clutter: at most two hints on the node
        if (bits.Count > 2) bits.RemoveRange(2, bits.Count - 2);
        return bits.Count == 0 ? "" : string.Join(" · ", bits);
    }
}
