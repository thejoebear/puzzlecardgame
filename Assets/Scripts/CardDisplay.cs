using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CardDisplay : MonoBehaviour
{
    public CardData cardData;
    public Image backgroundImage;
    public Image iconImage;
    public Image borderImage;
    public TextMeshProUGUI rankText;
    public TextMeshProUGUI categoryText;
    public TextMeshProUGUI factText;
    public GameObject backVisuals;
    public GameObject frontVisuals;

    private Shadow[] shadows;
    private bool liftFxReady;
    private bool layoutReady;

    private Image suitWashImage;
    private Image cornerPipImage;
    private TextMeshProUGUI suitCodeText;

    private bool isFaceUp = false;
    public bool IsFaceUp => isFaceUp;

    private bool isMystery = false;
    public bool IsMystery => isMystery;

    private VisualTheme currentTheme;
    private Color baseFrontColor = Color.white;

    private void Awake()
    {
        EnsurePresentation();
    }

    private void OnEnable()
    {
        EnsurePresentation();
        if (CardRegistry.Instance != null)
            CardRegistry.Instance.Register(this);
    }

    private void OnDisable()
    {
        if (CardRegistry.Instance != null)
            CardRegistry.Instance.Unregister(this);
    }

    private void EnsurePresentation()
    {
        EnsureFactLayout();
        EnsureTypography();
        EnsureBorderFrame();
        EnsureSuitLayers();
        EnsureLiftShadows();
    }

    private void EnsureTypography()
    {
        var style = UiTypography.Load();
        if (style == null) return;
        if (rankText != null && style.displayFont != null)
            rankText.font = style.displayFont;
        if (categoryText != null && style.bodyFont != null)
            categoryText.font = style.bodyFont;
        if (factText != null && style.bodyFont != null)
            factText.font = style.bodyFont;
        if (suitCodeText != null && style.displayFont != null)
            suitCodeText.font = style.displayFont;
    }

    private void EnsureFactLayout()
    {
        if (layoutReady) return;
        layoutReady = true;

        if (rankText != null)
        {
            var rt = rankText.rectTransform;
            rt.anchorMin = new Vector2(0.05f, 0.72f);
            rt.anchorMax = new Vector2(0.48f, 0.96f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 1f);
            rankText.alignment = TextAlignmentOptions.TopLeft;
            rankText.enableAutoSizing = true;
            rankText.fontSizeMin = 11f;
            rankText.fontSizeMax = 18f;
            rankText.overflowMode = TextOverflowModes.Ellipsis;
        }

        if (categoryText != null)
        {
            var rt = categoryText.rectTransform;
            rt.anchorMin = new Vector2(0.48f, 0.78f);
            rt.anchorMax = new Vector2(0.95f, 0.96f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(1f, 1f);
            categoryText.alignment = TextAlignmentOptions.TopRight;
            categoryText.enableAutoSizing = true;
            categoryText.fontSizeMin = 9f;
            categoryText.fontSizeMax = 13f;
            categoryText.overflowMode = TextOverflowModes.Ellipsis;
            categoryText.textWrappingMode = TextWrappingModes.NoWrap;
            categoryText.fontStyle = FontStyles.Bold;
        }

        if (iconImage != null)
        {
            // Center icon — facts no longer occupy the lower face.
            var rt = iconImage.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.42f);
            rt.anchorMax = new Vector2(0.5f, 0.42f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(96f, 96f);
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
        }

        // Facts live in Eternal Atlas only — keep play face readable.
        if (factText != null)
        {
            factText.text = "";
            factText.gameObject.SetActive(false);
        }
    }

    private void EnsureBorderFrame()
    {
        if (borderImage == null) return;

        var rt = borderImage.rectTransform;
        // Bold top suit bar — readable at board scale with the wash behind it.
        rt.anchorMin = new Vector2(0.06f, 0.955f);
        rt.anchorMax = new Vector2(0.94f, 0.995f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 1f);
        borderImage.raycastTarget = false;
        borderImage.type = Image.Type.Simple;
        borderImage.preserveAspect = false;
    }

    private void EnsureSuitLayers()
    {
        if (frontVisuals == null) return;

        if (suitWashImage == null)
        {
            Transform existing = frontVisuals.transform.Find("SuitWash");
            if (existing != null) suitWashImage = existing.GetComponent<Image>();
        }
        if (suitWashImage == null)
        {
            GameObject wash = new GameObject("SuitWash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            wash.transform.SetParent(frontVisuals.transform, false);
            wash.transform.SetAsFirstSibling();
            var rt = wash.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(6f, 6f);
            rt.offsetMax = new Vector2(-6f, -6f);
            suitWashImage = wash.GetComponent<Image>();
            suitWashImage.raycastTarget = false;
            suitWashImage.color = new Color(1f, 1f, 1f, 0f);
        }

        if (cornerPipImage == null)
        {
            Transform existing = frontVisuals.transform.Find("CornerPip");
            if (existing != null) cornerPipImage = existing.GetComponent<Image>();
        }
        if (cornerPipImage == null)
        {
            GameObject pip = new GameObject("CornerPip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            pip.transform.SetParent(frontVisuals.transform, false);
            var rt = pip.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.06f, 0.08f);
            rt.anchorMax = new Vector2(0.06f, 0.08f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(28f, 28f);
            cornerPipImage = pip.GetComponent<Image>();
            cornerPipImage.preserveAspect = true;
            cornerPipImage.raycastTarget = false;
            pip.SetActive(false);
        }

        if (suitCodeText == null)
        {
            Transform existing = frontVisuals.transform.Find("SuitCode");
            if (existing != null) suitCodeText = existing.GetComponent<TextMeshProUGUI>();
        }
        if (suitCodeText == null)
        {
            GameObject code = new GameObject("SuitCode", typeof(RectTransform));
            code.transform.SetParent(frontVisuals.transform, false);
            var rt = code.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.55f, 0.06f);
            rt.anchorMax = new Vector2(0.94f, 0.16f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            suitCodeText = code.AddComponent<TextMeshProUGUI>();
            suitCodeText.alignment = TextAlignmentOptions.BottomRight;
            suitCodeText.fontSize = 16f;
            suitCodeText.fontStyle = FontStyles.Bold;
            suitCodeText.raycastTarget = false;
            suitCodeText.text = "";
        }
    }

    private void EnsureLiftShadows()
    {
        if (liftFxReady) return;
        liftFxReady = true;

        void EnsureShadow(GameObject go)
        {
            if (go == null) return;
            Shadow[] all = go.GetComponents<Shadow>();
            Shadow drop = null;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && !(all[i] is Outline))
                {
                    drop = all[i];
                    break;
                }
            }
            if (drop == null) drop = go.AddComponent<Shadow>();
            drop.effectColor = new Color(0f, 0f, 0f, 0.55f);
            drop.effectDistance = new Vector2(3f, -3f);
            drop.useGraphicAlpha = true;
        }

        EnsureShadow(frontVisuals);
        EnsureShadow(backVisuals);

        var found = GetComponentsInChildren<Shadow>(true);
        var list = new System.Collections.Generic.List<Shadow>(found.Length);
        for (int i = 0; i < found.Length; i++)
        {
            if (found[i] != null && !(found[i] is Outline))
                list.Add(found[i]);
        }
        shadows = list.ToArray();
    }

    public void SetLift(float lift)
    {
        EnsureLiftShadows();

        float baseDistance = 2f;
        float maxDistance = 14f;
        float currentDistance = Mathf.Lerp(baseDistance, maxDistance, Mathf.Clamp01(lift));

        if (shadows != null)
        {
            for (int i = 0; i < shadows.Length; i++)
            {
                if (shadows[i] == null) continue;
                shadows[i].effectDistance = new Vector2(currentDistance, -currentDistance);
                Color c = shadows[i].effectColor;
                c.a = Mathf.Lerp(0.4f, 0.7f, Mathf.Clamp01(lift));
                shadows[i].effectColor = c;
            }
        }

        transform.localScale = Vector3.one * (1f + (lift * 0.05f));
    }

    public void SetCard(CardData data)
    {
        cardData = data;
        UpdateVisuals();
        UpdateAnomalyVisuals();
    }

    private void UpdateAnomalyVisuals()
    {
        if (cardData == null || cardData.anomaly == AnomalyType.None) return;

        if (AnomalySystem.Instance != null)
        {
            var def = AnomalySystem.Instance.GetDefinition(cardData.anomaly);
            if (def != null && backgroundImage != null)
                backgroundImage.color = def.themeColor;
        }
    }

    public void SetMystery(bool mystery)
    {
        isMystery = mystery;
        UpdateVisuals();
    }

    public void RevealMystery()
    {
        if (!isMystery) return;
        isMystery = false;
        UpdateVisuals();
        TryDiscoverAtlasFact();
        GetComponent<CardMotion>()?.Shake();
    }

    public void Flip(bool faceUp)
    {
        isFaceUp = faceUp;
        if (frontVisuals != null) frontVisuals.SetActive(isFaceUp);
        if (backVisuals != null) backVisuals.SetActive(!isFaceUp);
        if (isFaceUp && !isMystery)
            TryDiscoverAtlasFact();
    }

    /// <summary>Collection unlock only — never shown on the play face.</summary>
    private void TryDiscoverAtlasFact()
    {
        if (cardData == null || CollectionManager.Instance == null) return;
        string atlas = cardData.GetAtlasFact();
        if (!string.IsNullOrEmpty(atlas))
            CollectionManager.Instance.DiscoverFact(atlas);
    }

    public void UpdateVisuals()
    {
        if (cardData == null) return;
        EnsurePresentation();

        if (isMystery)
        {
            if (rankText != null) rankText.text = "?";
            if (categoryText != null)
            {
                categoryText.text = "???";
                categoryText.color = Color.gray;
            }
            if (factText != null)
            {
                factText.text = "";
                factText.gameObject.SetActive(false);
            }
            if (iconImage != null) iconImage.gameObject.SetActive(false);
            if (cornerPipImage != null) cornerPipImage.gameObject.SetActive(false);
            if (suitWashImage != null) suitWashImage.color = new Color(0.2f, 0.2f, 0.25f, 0.45f);
            if (suitCodeText != null) suitCodeText.text = "???";
            if (borderImage != null) borderImage.color = new Color(0.55f, 0.55f, 0.6f, 0.75f);
            return;
        }

        bool isHeader = cardData.rank == 1;
        bool orderMatters = SolitaireRules.Active.strictSequencing || SolitaireRules.Active.descendingTableau;
        if (rankText != null)
        {
            rankText.text = cardData.GetPlayRankLabel(orderMatters);
            rankText.fontStyle = isHeader || orderMatters ? FontStyles.Bold : FontStyles.Normal;
        }
        if (categoryText != null) categoryText.text = cardData.category.ToString().ToUpperInvariant();
        if (factText != null)
        {
            factText.text = "";
            factText.gameObject.SetActive(false);
        }

        CategoryVisuals visuals = currentTheme != null ? currentTheme.GetVisuals(cardData.category) : null;
        Color accent = visuals != null ? visuals.categoryColor : FallbackAccent(cardData.category);
        bool hasCategoryFront = visuals != null && visuals.cardFrontSprite != null;

        // Prefer per-category face art (the card itself) over the shared theme front.
        if (backgroundImage != null && hasCategoryFront)
            backgroundImage.sprite = visuals.cardFrontSprite;

        Sprite icon = null;
        if (cardData.icon != null)
            icon = cardData.icon;
        else if (visuals != null)
            icon = visuals.categoryIcon;

        if (iconImage != null)
        {
            // Category fronts already paint a large emblem — hide the center icon to avoid stacking.
            if (icon != null && !hasCategoryFront)
            {
                iconImage.sprite = icon;
                iconImage.color = Color.white;
                iconImage.gameObject.SetActive(true);
            }
            else
            {
                iconImage.gameObject.SetActive(false);
            }
        }

        if (cornerPipImage != null)
        {
            if (icon != null)
            {
                cornerPipImage.sprite = icon;
                cornerPipImage.color = Color.white;
                cornerPipImage.gameObject.SetActive(true);
            }
            else
            {
                cornerPipImage.gameObject.SetActive(false);
            }
        }

        // Light wash when using shared fronts; keep category art mostly clean.
        if (suitWashImage != null)
        {
            Color wash = accent;
            wash.a = hasCategoryFront ? (isHeader ? 0.12f : 0.06f) : (isHeader ? 0.42f : 0.32f);
            suitWashImage.color = wash;
        }

        if (backgroundImage != null)
        {
            if (hasCategoryFront)
            {
                // Preserve painted category face; slight lift for TOPIC cards.
                backgroundImage.color = isHeader ? new Color(1.05f, 1.05f, 1.05f, 1f) : Color.white;
            }
            else
            {
                Color face = Color.Lerp(baseFrontColor, accent, isHeader ? 0.28f : 0.18f);
                face.a = 1f;
                backgroundImage.color = face;
            }
        }

        if (borderImage != null)
        {
            Color frame = accent;
            frame.a = 0.95f;
            borderImage.color = frame;
        }

        if (frontVisuals != null)
        {
            var outline = frontVisuals.GetComponent<Outline>();
            if (outline == null) outline = frontVisuals.AddComponent<Outline>();
            outline.enabled = true;
            outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.95f);
            outline.effectDistance = new Vector2(3.5f, -3.5f);
            outline.useGraphicAlpha = true;
        }

        if (suitCodeText != null)
        {
            suitCodeText.text = GetSuitCode(cardData.category);
            suitCodeText.color = accent;
        }

        if (categoryText != null) categoryText.color = accent;
        if (rankText != null) rankText.color = Color.Lerp(accent, Color.white, 0.25f);
    }

    public void ApplyTheme(VisualTheme theme)
    {
        if (theme == null) return;
        currentTheme = theme;
        EnsurePresentation();

        bool isHeader = cardData != null && cardData.rank == 1;
        baseFrontColor = isHeader ? theme.headerColor : theme.cardFrontColor;

        if (backgroundImage != null)
        {
            if (theme.cardFrontSprite != null)
                backgroundImage.sprite = theme.cardFrontSprite;
            backgroundImage.color = baseFrontColor;
        }

        if (backVisuals != null)
        {
            Image backImage = backVisuals.GetComponent<Image>();
            if (backImage != null)
            {
                Sprite back = theme.cardBackSprite;
                var mgr = Object.FindAnyObjectByType<SolitaireManager>();
                if (mgr != null)
                {
                    Sprite equipped = mgr.ResolveEquippedCardBack(theme);
                    if (equipped != null) back = equipped;
                }
                if (back != null) backImage.sprite = back;
            }
        }

        UpdateVisuals();
    }

    private static string GetSuitCode(CardCategory category)
    {
        switch (category)
        {
            case CardCategory.Science: return "SCI";
            case CardCategory.History: return "HIS";
            case CardCategory.Geography: return "GEO";
            case CardCategory.Arts: return "ART";
            case CardCategory.Nature: return "NAT";
            case CardCategory.Technology: return "TECH";
            case CardCategory.Mythology: return "MYTH";
            case CardCategory.Literature: return "LIT";
            case CardCategory.Music: return "MUS";
            default: return category.ToString().Substring(0, Mathf.Min(3, category.ToString().Length)).ToUpperInvariant();
        }
    }

    private static Color FallbackAccent(CardCategory category)
    {
        switch (category)
        {
            case CardCategory.Science: return new Color(0.35f, 0.85f, 1f);
            case CardCategory.History: return new Color(1f, 0.78f, 0.3f);
            case CardCategory.Geography: return new Color(0.35f, 0.7f, 1f);
            case CardCategory.Arts: return new Color(1f, 0.45f, 0.8f);
            case CardCategory.Nature: return new Color(0.25f, 0.85f, 0.45f);
            case CardCategory.Technology: return new Color(0.55f, 0.65f, 1f);
            case CardCategory.Mythology: return new Color(1f, 0.45f, 0.25f);
            case CardCategory.Literature: return new Color(0.85f, 0.72f, 0.5f);
            case CardCategory.Music: return new Color(0.75f, 0.4f, 1f);
            default: return new Color(0.85f, 0.8f, 0.65f);
        }
    }
}
