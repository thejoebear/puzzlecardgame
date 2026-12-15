using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Runtime overlay that expands one restored atlas leaf for comfortable reading.
/// Built without prefab wiring so cloud edits stay playable.
/// </summary>
public class AtlasLeafDetailPanel : MonoBehaviour
{
    private CanvasGroup canvasGroup;
    private Image scrim;
    private Image card;
    private Image accent;
    private TextMeshProUGUI leafLabel;
    private TextMeshProUGUI titleLabel;
    private TextMeshProUGUI bodyLabel;
    private TextMeshProUGUI hintLabel;
    private Button closeButton;
    private Coroutine anim;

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

        // Full-screen scrim (also closes on tap)
        GameObject scrimGo = new GameObject("Scrim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        scrimGo.transform.SetParent(transform, false);
        RectTransform scrimRt = scrimGo.GetComponent<RectTransform>();
        scrimRt.anchorMin = Vector2.zero;
        scrimRt.anchorMax = Vector2.one;
        scrimRt.offsetMin = Vector2.zero;
        scrimRt.offsetMax = Vector2.zero;
        scrim = scrimGo.GetComponent<Image>();
        scrim.color = new Color(0.02f, 0.04f, 0.1f, 0.72f);
        closeButton = scrimGo.GetComponent<Button>();
        closeButton.transition = Selectable.Transition.None;
        closeButton.onClick.AddListener(Hide);

        // Card
        GameObject cardGo = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cardGo.transform.SetParent(transform, false);
        RectTransform cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(560f, 320f);
        card = cardGo.GetComponent<Image>();
        card.color = new Color(0.07f, 0.1f, 0.18f, 0.98f);
        card.raycastTarget = true;

        GameObject accentGo = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        accentGo.transform.SetParent(cardGo.transform, false);
        RectTransform accentRt = accentGo.GetComponent<RectTransform>();
        accentRt.anchorMin = new Vector2(0f, 0f);
        accentRt.anchorMax = new Vector2(0f, 1f);
        accentRt.pivot = new Vector2(0f, 0.5f);
        accentRt.sizeDelta = new Vector2(6f, 0f);
        accent = accentGo.GetComponent<Image>();
        accent.raycastTarget = false;

        leafLabel = CreateText(cardGo.transform, "LeafLabel", new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.96f), 15f, FontStyles.Bold);
        titleLabel = CreateText(cardGo.transform, "TitleLabel", new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.84f), 26f, FontStyles.Bold);
        bodyLabel = CreateText(cardGo.transform, "BodyLabel", new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.62f), 18f, FontStyles.Normal);
        hintLabel = CreateText(cardGo.transform, "HintLabel", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.16f), 14f, FontStyles.Italic);
        hintLabel.color = new Color(0.7f, 0.78f, 0.9f, 0.75f);
        hintLabel.text = "Tap outside to close";

        gameObject.SetActive(false);
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, Vector2 min, Vector2 max, float size, FontStyles style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = new Vector2(18f, 4f);
        rt.offsetMax = new Vector2(-18f, -4f);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.enableWordWrapping = true;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    public void Show(int index, string title, string body, CardCategory category)
    {
        BuildIfNeeded();
        Color ink = AtlasCategoryPalette.For(category);
        if (accent != null) accent.color = ink;
        if (leafLabel != null)
        {
            leafLabel.text = $"LEAF {(index + 1):00} · {category.ToString().ToUpperInvariant()}";
            leafLabel.color = ink;
        }
        if (titleLabel != null) titleLabel.text = string.IsNullOrEmpty(title) ? $"Leaf {(index + 1):00}" : title;
        if (bodyLabel != null) bodyLabel.text = body;

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(FadeIn());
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
