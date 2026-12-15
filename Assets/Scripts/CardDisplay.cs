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

    private bool isFaceUp = false;
    public bool IsFaceUp => isFaceUp;

    private bool isMystery = false;
    public bool IsMystery => isMystery;

    private void OnEnable()
    {
        shadows = GetComponentsInChildren<Shadow>(true);
        if (CardRegistry.Instance != null)
        {
            CardRegistry.Instance.Register(this);
        }
    }

    public void SetLift(float lift)
    {
        float baseDistance = 2f;
        float maxDistance = Screen.width > Screen.height ? 24f : 17f;
        float currentDistance = Mathf.Lerp(baseDistance, maxDistance, lift);

        if (shadows != null)
        {
            foreach (var shadow in shadows)
            {
                if (shadow != null)
                {
                    shadow.effectDistance = new Vector2(currentDistance, -currentDistance);
                }
            }
        }
        float scaleAmp = Screen.width > Screen.height ? 0.075f : 0.055f;
        transform.localScale = Vector3.one * (1f + (lift * scaleAmp));
    }

    private void OnDisable()
    {
        if (CardRegistry.Instance != null)
        {
            CardRegistry.Instance.Unregister(this);
        }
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
            {
                backgroundImage.color = def.themeColor;
            }
        }
    }

    public void SetMystery(bool mystery)
{
        isMystery = mystery;
        UpdateVisuals();
    }

    public void RevealMystery()
    {
        if (isMystery)
        {
            isMystery = false;
            UpdateVisuals();
            GetComponent<CardMotion>()?.RevealPop();
            if (borderImage != null)
                StartCoroutine(FlashRevealBorder());
            FeelFeedback.Ensure()?.MysteryReveal(transform.position);
            FirstSessionHook.Instance?.NotifyMysteryRevealed();
        }
    }

    private System.Collections.IEnumerator FlashRevealBorder()
    {
        if (borderImage == null) yield break;
        Color from = borderImage.color;
        Color flash = new Color(1f, 0.97f, 0.78f, 1f);
        float elapsed = 0f;
        while (elapsed < 0.22f)
        {
            elapsed += Time.deltaTime;
            borderImage.color = Color.Lerp(flash, from, elapsed / 0.22f);
            yield return null;
        }
        borderImage.color = from;
    }

    public void Flip(bool faceUp, bool animate = false)
    {
        bool wasUp = isFaceUp;
        isFaceUp = faceUp;
        if (frontVisuals != null) frontVisuals.SetActive(isFaceUp);
        if (backVisuals != null) backVisuals.SetActive(!isFaceUp);
        if (animate && !wasUp && faceUp && Application.isPlaying)
            GetComponent<CardMotion>()?.FlipReveal();
    }

    private VisualTheme currentTheme;

    public void UpdateVisuals()
    {
        if (cardData == null) return;

        if (isMystery)
        {
            rankText.text = "?";
            categoryText.text = "???";
            factText.text = "Hidden archive — sort to reveal.";
            if (iconImage != null)
            {
                bool hasMysteryIcon = currentTheme != null && currentTheme.mysteryIconSprite != null;
                iconImage.sprite = hasMysteryIcon ? currentTheme.mysteryIconSprite : null;
                iconImage.gameObject.SetActive(hasMysteryIcon);
                iconImage.color = Color.white;
            }
            // Cool violet border so mystery cards read as a modifier, not damaged art
            if (borderImage != null) borderImage.color = new Color(0.62f, 0.5f, 0.92f, 1f);
            categoryText.color = new Color(0.8f, 0.74f, 0.98f, 1f);
            return;
        }

        bool isHeader = cardData.rank == 1;
        rankText.text = isHeader ? "TOPIC" : cardData.GetRankString();
        categoryText.text = cardData.category.ToString();
        factText.text = cardData.fact;

        // Always bold rank so placement (TOPIC vs build ranks) reads on small boards
        rankText.fontStyle = FontStyles.Bold;
        // Landscape stacks: bump rank size so overlapped faces stay glanceable
        bool landscape = Screen.width > Screen.height;
        if (rankText != null)
            rankText.fontSize = landscape ? (isHeader ? 26f : 30f) : (isHeader ? 24f : 28f);
        if (categoryText != null)
            categoryText.fontSize = landscape ? 16f : 18f;

        if (currentTheme != null)
        {
            var visuals = currentTheme.GetVisuals(cardData.category);
            if (visuals != null)
            {
                if (iconImage != null)
                {
                    iconImage.sprite = visuals.categoryIcon;
                    iconImage.gameObject.SetActive(visuals.categoryIcon != null);
                    iconImage.color = Color.white;
                }

                if (borderImage != null)
                {
                    // Boost saturation/intensity for Bloom + board readability
                    Color glowColor = visuals.categoryColor;
                    float h, s, v;
                    Color.RGBToHSV(glowColor, out h, out s, out v);
                    glowColor = Color.HSVToRGB(h, s, Mathf.Max(v, 1.5f));
                    borderImage.color = glowColor;
                }

                categoryText.color = visuals.categoryColor;
                if (rankText != null)
                    rankText.color = visuals.categoryColor;

                // Stronger face tint so same-category stacks read at a glance on small boards
                if (backgroundImage != null && cardData.anomaly == AnomalyType.None)
                {
                    Color baseFace = isHeader ? currentTheme.headerColor : currentTheme.cardFrontColor;
                    backgroundImage.color = Color.Lerp(baseFace, visuals.categoryColor, isHeader ? 0.45f : 0.28f);
                }
            }
        }
        else
        {
            if (iconImage != null) iconImage.gameObject.SetActive(false);
        }
    }

    public void ApplyTheme(VisualTheme theme)
    {
        if (theme == null) return;
        currentTheme = theme;

        bool isHeader = cardData != null && cardData.rank == 1;
        if (backgroundImage != null)
        {
            if (theme.cardFrontSprite != null)
                backgroundImage.sprite = theme.cardFrontSprite;
            backgroundImage.color = isHeader ? theme.headerColor : theme.cardFrontColor;
        }
        
        // Find back image component
        if (backVisuals != null)
        {
            Image backImage = backVisuals.GetComponent<Image>();
            if (backImage != null && theme.cardBackSprite != null)
            {
                backImage.sprite = theme.cardBackSprite;
            }
        }

        UpdateVisuals(); // Re-apply visuals with theme data
        // Theme colors overwrite anomaly tint — re-apply after theme
        UpdateAnomalyVisuals();
    }
}
