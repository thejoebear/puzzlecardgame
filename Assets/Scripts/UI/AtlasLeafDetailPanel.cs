using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;

/// <summary>
/// Runtime overlay that expands one restored atlas leaf for comfortable reading.
/// Supports prev/next among currently browsable restored leaves.
/// </summary>
public class AtlasLeafDetailPanel : MonoBehaviour
{
    public struct LeafPage
    {
        public int index;
        public string title;
        public string body;
        public CardCategory category;
        public bool hasPrev;
        public bool hasNext;
    }

    private CanvasGroup canvasGroup;
    private Image scrim;
    private Image card;
    private Image accent;
    private TextMeshProUGUI leafLabel;
    private TextMeshProUGUI titleLabel;
    private TextMeshProUGUI bodyLabel;
    private TextMeshProUGUI hintLabel;
    private Button closeButton;
    private Button prevButton;
    private Button nextButton;
    private TextMeshProUGUI prevLabel;
    private TextMeshProUGUI nextLabel;
    private ScrollRect bodyScroll;
    private Coroutine anim;

    private int currentIndex = -1;
    private Func<int, int, LeafPage?> pageProvider;

    public static AtlasLeafDetailPanel Ensure(Transform atlasPanelRoot)
    {
        if (atlasPanelRoot == null) return null;

        Transform existing = atlasPanelRoot.Find("AtlasLeafDetailPanel");
        GameObject go = existing != null ? existing.gameObject : null;
        if (go == null)
        {
            go = new GameObject("AtlasLeafDetailPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(AtlasLeafDetailPanel));
            go.transform.SetParent(atlasPanelRoot, false);
        }

        var panel = go.GetComponent<AtlasLeafDetailPanel>();
        panel.BuildIfNeeded();
        return panel;
    }

    public void SetPageProvider(Func<int, int, LeafPage?> provider)
    {
        pageProvider = provider;
    }

    void Update()
    {
        if (!gameObject.activeInHierarchy) return;
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
            Hide();
        else if (Input.GetKeyDown(KeyCode.LeftArrow))
            Step(-1);
        else if (Input.GetKeyDown(KeyCode.RightArrow))
            Step(1);
    }

    private void BuildIfNeeded()
    {
        if (canvasGroup != null) return;

        RectTransform root = transform as RectTransform;
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;

        GameObject scrimGo = new GameObject("Scrim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        scrimGo.transform.SetParent(transform, false);
        RectTransform scrimRt = scrimGo.GetComponent<RectTransform>();
        scrimRt.anchorMin = Vector2.zero;
        scrimRt.anchorMax = Vector2.one;
        scrimRt.offsetMin = Vector2.zero;
        scrimRt.offsetMax = Vector2.zero;
        scrim = scrimGo.GetComponent<Image>();
        scrim.color = new Color(0.02f, 0.04f, 0.1f, 0.78f);
        closeButton = scrimGo.GetComponent<Button>();
        closeButton.transition = Selectable.Transition.None;
        closeButton.onClick.AddListener(Hide);

        GameObject cardGo = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cardGo.transform.SetParent(transform, false);
        RectTransform cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        bool landscape = Screen.width > Screen.height;
        // Larger reading surface — denser facts need more vertical room.
        cardRt.sizeDelta = landscape ? new Vector2(680f, 360f) : new Vector2(600f, 420f);
        card = cardGo.GetComponent<Image>();
        card.color = new Color(0.06f, 0.09f, 0.16f, 0.98f);
        card.raycastTarget = true;

        GameObject accentGo = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        accentGo.transform.SetParent(cardGo.transform, false);
        RectTransform accentRt = accentGo.GetComponent<RectTransform>();
        accentRt.anchorMin = new Vector2(0f, 0f);
        accentRt.anchorMax = new Vector2(0f, 1f);
        accentRt.pivot = new Vector2(0f, 0.5f);
        accentRt.sizeDelta = new Vector2(7f, 0f);
        accent = accentGo.GetComponent<Image>();
        accent.raycastTarget = false;

        leafLabel = CreateText(cardGo.transform, "LeafLabel", new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.97f), 16f, FontStyles.Bold);
        titleLabel = CreateText(cardGo.transform, "TitleLabel", new Vector2(0.05f, 0.70f), new Vector2(0.95f, 0.88f), 28f, FontStyles.Bold);
        titleLabel.enableWordWrapping = true;

        // Scrollable body for long densified trivia.
        GameObject scrollGo = new GameObject("BodyScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollGo.transform.SetParent(cardGo.transform, false);
        RectTransform scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = new Vector2(0.05f, 0.22f);
        scrollRt.anchorMax = new Vector2(0.95f, 0.70f);
        scrollRt.offsetMin = Vector2.zero;
        scrollRt.offsetMax = Vector2.zero;
        Image scrollBg = scrollGo.GetComponent<Image>();
        scrollBg.color = new Color(1f, 1f, 1f, 0.03f);
        scrollBg.raycastTarget = true;

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollGo.transform, false);
        RectTransform vpRt = viewport.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = new Vector2(8f, 6f);
        vpRt.offsetMax = new Vector2(-8f, -6f);
        Image vpImg = viewport.GetComponent<Image>();
        vpImg.color = new Color(1f, 1f, 1f, 0.01f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        RectTransform contentRt = content.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(0f, 0f);
        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        bodyLabel = CreateText(content.transform, "BodyLabel", Vector2.zero, Vector2.one, 19f, FontStyles.Normal);
        RectTransform bodyRt = bodyLabel.rectTransform;
        bodyRt.anchorMin = new Vector2(0f, 1f);
        bodyRt.anchorMax = new Vector2(1f, 1f);
        bodyRt.pivot = new Vector2(0.5f, 1f);
        bodyRt.anchoredPosition = Vector2.zero;
        bodyRt.sizeDelta = new Vector2(0f, 0f);
        bodyLabel.enableWordWrapping = true;
        bodyLabel.alignment = TextAlignmentOptions.TopLeft;
        bodyLabel.color = new Color(0.92f, 0.95f, 1f, 1f);
        bodyLabel.lineSpacing = 8f;
        var bodyFitter = bodyLabel.gameObject.AddComponent<ContentSizeFitter>();
        bodyFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        bodyScroll = scrollGo.GetComponent<ScrollRect>();
        bodyScroll.viewport = vpRt;
        bodyScroll.content = contentRt;
        bodyScroll.horizontal = false;
        bodyScroll.vertical = true;
        bodyScroll.movementType = ScrollRect.MovementType.Clamped;
        bodyScroll.scrollSensitivity = 28f;

        hintLabel = CreateText(cardGo.transform, "HintLabel", new Vector2(0.24f, 0.05f), new Vector2(0.76f, 0.16f), 13f, FontStyles.Italic);
        hintLabel.color = new Color(0.7f, 0.78f, 0.9f, 0.8f);
        hintLabel.alignment = TextAlignmentOptions.Center;
        hintLabel.text = "Esc closes · ← → browse leaves";

        prevButton = CreateNavButton(cardGo.transform, "PrevButton", new Vector2(0.03f, 0.04f), new Vector2(0.22f, 0.17f), "‹ Prev", out prevLabel);
        nextButton = CreateNavButton(cardGo.transform, "NextButton", new Vector2(0.78f, 0.04f), new Vector2(0.97f, 0.17f), "Next ›", out nextLabel);
        prevButton.onClick.AddListener(() => Step(-1));
        nextButton.onClick.AddListener(() => Step(1));

        gameObject.SetActive(false);
    }

    private Button CreateNavButton(Transform parent, string name, Vector2 min, Vector2 max, string label, out TextMeshProUGUI text)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = new Vector2(4f, 2f);
        rt.offsetMax = new Vector2(-4f, -2f);
        Image img = go.GetComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.1f);
        Button btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.ColorTint;
        text = CreateText(go.transform, "Label", Vector2.zero, Vector2.one, 16f, FontStyles.Bold);
        text.alignment = TextAlignmentOptions.Center;
        text.text = label;
        text.raycastTarget = false;
        return btn;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, Vector2 min, Vector2 max, float size, FontStyles style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = new Vector2(10f, 2f);
        rt.offsetMax = new Vector2(-10f, -2f);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.enableWordWrapping = true;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    public void Show(int index, string title, string body, CardCategory category, bool hasPrev = false, bool hasNext = false)
    {
        BuildIfNeeded();
        // Rebuild sizing for current orientation each open.
        if (card != null)
        {
            RectTransform cardRt = card.rectTransform;
            bool landscape = Screen.width > Screen.height;
            cardRt.sizeDelta = landscape ? new Vector2(680f, 360f) : new Vector2(600f, 420f);
        }

        currentIndex = index;
        ApplyPage(index, title, body, category, hasPrev, hasNext);
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(FadeIn());
    }

    private void ApplyPage(int index, string title, string body, CardCategory category, bool hasPrev, bool hasNext)
    {
        Color ink = AtlasCategoryPalette.For(category);
        if (accent != null) accent.color = ink;
        if (leafLabel != null)
        {
            leafLabel.text = $"LEAF {(index + 1):00} · {category.ToString().ToUpperInvariant()}";
            leafLabel.color = ink;
        }
        if (titleLabel != null)
        {
            titleLabel.text = string.IsNullOrEmpty(title) ? $"Leaf {(index + 1):00}" : title;
            titleLabel.color = Color.Lerp(Color.white, ink, 0.25f);
        }
        if (bodyLabel != null)
        {
            bodyLabel.text = body;
            if (bodyScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                bodyScroll.verticalNormalizedPosition = 1f;
            }
        }

        if (prevButton != null) prevButton.interactable = hasPrev;
        if (nextButton != null) nextButton.interactable = hasNext;
        if (prevLabel != null) prevLabel.color = hasPrev ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        if (nextLabel != null) nextLabel.color = hasNext ? Color.white : new Color(1f, 1f, 1f, 0.35f);
    }

    private void Step(int delta)
    {
        if (pageProvider == null || currentIndex < 0) return;
        LeafPage? page = pageProvider(currentIndex, delta);
        if (!page.HasValue) return;
        currentIndex = page.Value.index;
        ApplyPage(page.Value.index, page.Value.title, page.Value.body, page.Value.category, page.Value.hasPrev, page.Value.hasNext);
    }

    public void Hide()
    {
        if (!gameObject.activeSelf) return;
        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(FadeOut());
    }

    private IEnumerator FadeIn()
    {
        canvasGroup.alpha = 0f;
        float t = 0f;
        while (t < 0.2f)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(t / 0.2f);
            yield return null;
        }
        canvasGroup.alpha = 1f;
        anim = null;
    }

    private IEnumerator FadeOut()
    {
        float start = canvasGroup.alpha;
        float t = 0f;
        while (t < 0.18f)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, 0f, t / 0.18f);
            yield return null;
        }
        canvasGroup.alpha = 0f;
        gameObject.SetActive(false);
        anim = null;
    }
}
