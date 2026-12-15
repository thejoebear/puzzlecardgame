using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;

/// <summary>
/// Runtime-friendly fact row for Eternal Atlas. Works with the legacy TMP-only prefab
/// or builds a readable layout if the prefab is a bare text node.
/// </summary>
public class AtlasFactEntryView : MonoBehaviour
{
    public TextMeshProUGUI indexLabel;
    public TextMeshProUGUI titleLabel;
    public TextMeshProUGUI bodyLabel;
    public Image accentBar;
    public CanvasGroup canvasGroup;
    public Button hitButton;
    public TextMeshProUGUI newBadge;

    private int boundIndex;
    private string boundTitle;
    private string boundBody;
    private bool boundDiscovered;
    private CardCategory boundCategory;
    private Action<AtlasFactEntryView> onSelected;

    private static readonly Color RevealedInk = new Color(0.92f, 0.95f, 1f, 1f);
    private static readonly Color RevealedTitle = new Color(0.78f, 0.88f, 1f, 1f);
    private static readonly Color HiddenInk = new Color(0.55f, 0.62f, 0.78f, 0.55f);
    private static readonly Color NewGlow = new Color(1f, 0.86f, 0.45f, 1f);
    private static readonly Color AccentRevealed = new Color(0.45f, 0.72f, 1f, 0.95f);
    private static readonly Color AccentHidden = new Color(0.35f, 0.4f, 0.55f, 0.35f);
    private static readonly Color AccentComplete = new Color(1f, 0.84f, 0.35f, 1f);
    private static readonly Color AccentNew = new Color(1f, 0.78f, 0.28f, 1f);

    public static AtlasFactEntryView Bind(GameObject entry)
    {
        if (entry == null) return null;
        var view = entry.GetComponent<AtlasFactEntryView>();
        if (view == null) view = entry.AddComponent<AtlasFactEntryView>();
        view.EnsureLayout();
        return view;
    }

    private void EnsureLayout()
    {
        if (canvasGroup == null)
            canvasGroup = gameObject.GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();

        RectTransform root = transform as RectTransform;
        if (root != null)
        {
            root.anchorMin = new Vector2(0f, 1f);
            root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(0f, 86f);
        }

        LayoutElement layout = gameObject.GetComponent<LayoutElement>();
        if (layout == null) layout = gameObject.AddComponent<LayoutElement>();
        layout.minHeight = 78f;
        layout.preferredHeight = 86f;
        layout.flexibleWidth = 1f;

        // Legacy prefab is a single TMP on the root — repurpose it as the body.
        TextMeshProUGUI rootTmp = GetComponent<TextMeshProUGUI>();
        if (bodyLabel == null)
        {
            if (rootTmp != null) bodyLabel = rootTmp;
            else bodyLabel = GetComponentInChildren<TextMeshProUGUI>();
        }

        if (indexLabel == null)
            indexLabel = FindOrCreateLabel("IndexLabel", new Vector2(0f, 0f), new Vector2(0.12f, 1f), 15f, FontStyles.Bold);

        if (titleLabel == null)
            titleLabel = FindOrCreateLabel("TitleLabel", new Vector2(0.12f, 0.52f), new Vector2(1f, 1f), 17f, FontStyles.Bold);

        if (bodyLabel != null)
        {
            RectTransform bodyRt = bodyLabel.rectTransform;
            bodyRt.anchorMin = new Vector2(0.12f, 0f);
            bodyRt.anchorMax = new Vector2(1f, 0.58f);
            bodyRt.offsetMin = new Vector2(8f, 6f);
            bodyRt.offsetMax = new Vector2(-10f, -2f);
            bodyLabel.fontSize = 15f;
            bodyLabel.enableWordWrapping = true;
            bodyLabel.alignment = TextAlignmentOptions.TopLeft;
            bodyLabel.richText = true;
        }

        if (accentBar == null)
        {
            Transform existing = transform.Find("AccentBar");
            GameObject barGo;
            if (existing != null) barGo = existing.gameObject;
            else
            {
                barGo = new GameObject("AccentBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                barGo.transform.SetParent(transform, false);
                barGo.transform.SetAsFirstSibling();
            }

            RectTransform barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 0.12f);
            barRt.anchorMax = new Vector2(0f, 0.88f);
            barRt.pivot = new Vector2(0f, 0.5f);
            barRt.sizeDelta = new Vector2(4f, 0f);
            barRt.anchoredPosition = new Vector2(2f, 0f);
            accentBar = barGo.GetComponent<Image>();
            accentBar.raycastTarget = false;
        }

        if (hitButton == null)
        {
            hitButton = gameObject.GetComponent<Button>();
            if (hitButton == null) hitButton = gameObject.AddComponent<Button>();
            hitButton.transition = Selectable.Transition.None;
            // Need a graphic for raycasts — use accent or an invisible image.
            Image hitGraphic = gameObject.GetComponent<Image>();
            if (hitGraphic == null)
            {
                hitGraphic = gameObject.AddComponent<Image>();
                hitGraphic.color = new Color(1f, 1f, 1f, 0.01f);
            }
            hitGraphic.raycastTarget = true;
            hitButton.targetGraphic = hitGraphic;
            hitButton.onClick.RemoveAllListeners();
            hitButton.onClick.AddListener(() => onSelected?.Invoke(this));
        }

        if (newBadge == null)
        {
            Transform existingBadge = transform.Find("NewBadge");
            GameObject badgeGo = existingBadge != null ? existingBadge.gameObject : null;
            if (badgeGo == null)
            {
                badgeGo = new GameObject("NewBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                badgeGo.transform.SetParent(transform, false);
            }

            RectTransform badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.78f, 0.62f);
            badgeRt.anchorMax = new Vector2(1f, 0.95f);
            badgeRt.offsetMin = new Vector2(0f, 0f);
            badgeRt.offsetMax = new Vector2(-6f, -2f);
            newBadge = badgeGo.GetComponent<TextMeshProUGUI>();
            newBadge.fontSize = 12f;
            newBadge.fontStyle = FontStyles.Bold;
            newBadge.alignment = TextAlignmentOptions.MidlineRight;
            newBadge.color = NewGlow;
            newBadge.text = "NEW";
            newBadge.raycastTarget = false;
            badgeGo.SetActive(false);
        }
    }

    public void BindClick(Action<AtlasFactEntryView> handler)
    {
        onSelected = handler;
        EnsureLayout();
        if (hitButton != null)
        {
            hitButton.onClick.RemoveAllListeners();
            hitButton.onClick.AddListener(() => onSelected?.Invoke(this));
        }
    }

    public int Index => boundIndex;
    public string Title => boundTitle;
    public string Body => boundBody;
    public bool Discovered => boundDiscovered;
    public CardCategory Category => boundCategory;

    private TextMeshProUGUI FindOrCreateLabel(string name, Vector2 anchorMin, Vector2 anchorMax, float size, FontStyles style)
    {
        Transform existing = transform.Find(name);
        GameObject go;
        if (existing != null) go = existing.gameObject;
        else
        {
            go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(transform, false);
        }

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = new Vector2(8f, 2f);
        rt.offsetMax = new Vector2(-8f, -2f);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.enableWordWrapping = true;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.raycastTarget = false;
        tmp.richText = true;
        return tmp;
    }

    public void Apply(int index, string title, string body, bool discovered, bool isNew, bool categoryComplete, CardCategory category = CardCategory.Science)
    {
        EnsureLayout();

        boundIndex = index;
        boundTitle = title;
        boundBody = body;
        boundDiscovered = discovered;
        boundCategory = category;

        Color catInk = AtlasCategoryPalette.For(category);
        string leaf = $"LEAF {(index + 1):00}";
        if (indexLabel != null)
        {
            indexLabel.text = leaf;
            indexLabel.color = discovered ? (isNew ? NewGlow : catInk) : HiddenInk;
        }

        if (discovered)
        {
            if (titleLabel != null)
            {
                titleLabel.text = string.IsNullOrEmpty(title) ? leaf : title;
                titleLabel.color = isNew ? NewGlow : Color.Lerp(RevealedTitle, catInk, 0.55f);
            }

            if (bodyLabel != null)
            {
                // List rows keep a compact preview; full text opens in the detail panel.
                bodyLabel.text = TruncatePreview(body, 110);
                bodyLabel.color = RevealedInk;
            }

            if (accentBar != null)
            {
                if (isNew) accentBar.color = AccentNew;
                else if (categoryComplete) accentBar.color = AccentComplete;
                else accentBar.color = catInk;
            }

            if (hitButton != null) hitButton.interactable = true;
            if (newBadge != null) newBadge.gameObject.SetActive(isNew);
        }
        else
        {
            if (titleLabel != null)
            {
                titleLabel.text = "◈ Sealed Archive";
                titleLabel.color = HiddenInk;
            }

            if (bodyLabel != null)
            {
                bodyLabel.text = "Still dark in the journal — clear this topic’s constellation to restore the leaf.";
                bodyLabel.color = HiddenInk;
            }

            if (accentBar != null)
                accentBar.color = AtlasCategoryPalette.Dim(category, 0.28f);

            if (hitButton != null) hitButton.interactable = false;
            if (newBadge != null) newBadge.gameObject.SetActive(false);
        }

        if (canvasGroup != null)
            canvasGroup.alpha = discovered ? 1f : 0.72f;
    }

    private static string TruncatePreview(string text, int max)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= max) return text;
        return text.Substring(0, max - 1).TrimEnd() + "…";
    }

    public IEnumerator PlayRevealPulse(float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        if (canvasGroup == null) yield break;

        float t = 0f;
        while (t < 0.45f)
        {
            t += Time.unscaledDeltaTime;
            float u = t / 0.45f;
            canvasGroup.alpha = Mathf.Lerp(0.15f, 1f, u);
            transform.localScale = Vector3.Lerp(new Vector3(0.98f, 0.92f, 1f), Vector3.one, u);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        transform.localScale = Vector3.one;
    }
}
