using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class LevelNodeView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public RectTransform rectTransform;
    public Button button;
    public Image image;
    public Image glowImage;
    public TextMeshProUGUI label;
    public GameObject[] starIndicators;

    [Header("Interaction Settings")]
    public float hoverScale = 1.2f;
    public float pressScale = 0.76f;
    public float transitionSpeed = 20f;

    private Vector3 targetScale = Vector3.one;

    [Header("State Colors")]
    public float glowIntensity = 1.8f;
    public Color lockedColor = new Color(0.3f, 0.3f, 0.3f, 0.5f);
    public Color lockedGlow = new Color(0.0f, 1.0f, 1.0f, 0.15f);
    
    public Color currentGlow = new Color(0.8f, 1.0f, 1.0f, 1.0f);
    public Color nebulaGlow = new Color(1.0f, 0.5f, 1.0f, 1.0f);
    public Color currentLabel = Color.white;

    public Color completedGlow1Star = new Color(0.8f, 0.5f, 0.2f, 0.8f); // Bronze
    public Color completedGlow2Star = new Color(0.7f, 0.7f, 0.8f, 0.8f); // Silver
    public Color completedGlow3Star = new Color(1.0f, 0.9f, 0.4f, 1.0f); // Gold

    private bool isPulsing = false;
    private float pulseTime = 0;
    private Vector3 baseScale = Vector3.one;
    private Coroutine appearRoutine;

    public void SetState(bool isUnlocked, bool isCurrent, int stars, string levelName, bool isNebula, bool isBoss = false)
    {
        if (button != null) button.interactable = isUnlocked;

        isPulsing = isCurrent;

        // Scale boss / current nodes for hierarchy; keep base for hover restore
        baseScale = isBoss ? Vector3.one * 2.36f : (isCurrent ? Vector3.one * 2.08f : Vector3.one);
        targetScale = baseScale;

        if (!isUnlocked)
        {
            if (image != null) image.color = lockedColor;
            if (glowImage != null)
            {
                Color c = isNebula ? new Color(0.5f, 0.0f, 0.5f, 0.2f) : lockedGlow;
                glowImage.color = new Color(c.r * glowIntensity, c.g * glowIntensity, c.b * glowIntensity, c.a);
            }
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.text = "???";
                label.color = new Color(1, 1, 1, 0.4f);
                ApplyLabelLayout(compact: true, emphasized: false);
            }
        }
        else if (isCurrent)
        {
            if (image != null) image.color = Color.white;
            if (glowImage != null)
            {
                Color c = isNebula ? nebulaGlow : currentGlow;
                glowImage.color = new Color(c.r * glowIntensity, c.g * glowIntensity, c.b * glowIntensity, c.a);
            }
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.text = levelName;
                label.color = currentLabel;
                ApplyLabelLayout(compact: false, emphasized: true);
            }
        }
        else // Completed (Unlocked but not current)
        {
            if (image != null) image.color = Color.white;
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.text = levelName;
                label.color = new Color(1f, 1f, 1f, 0.85f);
                bool numericOnly = levelName != null && levelName.Length <= 2;
                ApplyLabelLayout(compact: numericOnly, emphasized: isBoss);
            }

            if (glowImage != null)
            {
                if (stars > 0)
                {
                    Color c = Color.white;
                    switch (stars)
                    {
                        case 3: c = completedGlow3Star; break;
                        case 2: c = completedGlow2Star; break;
                        case 1: c = completedGlow1Star; break;
                    }
                    glowImage.color = new Color(c.r * glowIntensity, c.g * glowIntensity, c.b * glowIntensity, c.a);
                }
                else
                {
                    Color c = isNebula ? new Color(1.0f, 0.5f, 1.0f, 0.5f) : new Color(0.6f, 0.8f, 1.0f, 0.5f);
                    glowImage.color = new Color(c.r * glowIntensity, c.g * glowIntensity, c.b * glowIntensity, c.a);
                }
            }
        }

        if (starIndicators != null)
        {
            float starScale = Screen.width > Screen.height ? 0.92f : 1.02f;
            for (int i = 0; i < starIndicators.Length; i++)
            {
                if (starIndicators[i] == null) continue;
                bool active = i < stars;
                if (active && !starIndicators[i].activeSelf)
                {
                    // If turning on, trigger pop
                    starIndicators[i].SetActive(true);
                    StartCoroutine(PopStar(starIndicators[i].transform, i * 0.07f, starScale));
                }
                else
                {
                    starIndicators[i].SetActive(active);
                    if (active) starIndicators[i].transform.localScale = Vector3.one * starScale;
                }
            }
        }
    }

    /// <summary>Staggered constellation assemble — hold at zero, then ease to baseScale.</summary>
    public void PlayAppear(float delay)
    {
        if (appearRoutine != null) StopCoroutine(appearRoutine);
        appearRoutine = StartCoroutine(AppearRoutine(delay));
    }

    private System.Collections.IEnumerator AppearRoutine(float delay)
    {
        Vector3 saved = baseScale;
        targetScale = Vector3.zero;
        transform.localScale = Vector3.zero;
        if (delay > 0f) yield return new WaitForSeconds(delay);
        targetScale = saved;
    }

    private void ApplyLabelLayout(bool compact, bool emphasized)
    {
        if (label == null) return;
        RectTransform labelRt = label.rectTransform;
        if (labelRt != null)
        {
            // Sit closer under the star so landscape ellipses stay readable
            bool multiLine = label.text != null && label.text.IndexOf('\n') >= 0;
            labelRt.anchoredPosition = new Vector2(0f, compact ? -14f : (multiLine ? -26f : -20f));
            labelRt.sizeDelta = emphasized
                ? new Vector2(196f, multiLine ? 72f : 56f)
                : (compact ? new Vector2(80f, 30f) : new Vector2(160f, 42f));
        }

        label.enableAutoSizing = false;
        bool landscape = Screen.width > Screen.height;
        label.fontSize = emphasized
            ? (landscape ? 16f : 17f)
            : (compact ? (landscape ? 12f : 13f) : (landscape ? 13.5f : 14.5f));
        label.characterSpacing = compact ? -2f : 0f;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    private System.Collections.IEnumerator PopStar(Transform star, float delay, float endScale = 1f)
    {
        if (star == null) yield break;
        star.localScale = Vector3.zero;
        yield return new WaitForSeconds(delay);
        if (star == null) yield break;
        
        float elapsed = 0;
        float duration = 0.26f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // Overshoot curve: 0 -> 1.35 -> 1.0
            float s = 0;
            if (t < 0.65f) s = Mathf.Lerp(0, 1.35f * endScale, t / 0.65f);
            else s = Mathf.Lerp(1.35f * endScale, endScale, (t - 0.65f) / 0.35f);
            
            star.localScale = Vector3.one * s;
            yield return null;
        }
        star.localScale = Vector3.one * endScale;
    }

    private void Update()
    {
        Vector3 desired = targetScale;
        if (isPulsing)
        {
            pulseTime += Time.deltaTime * 4.2f;
            if (glowImage != null)
            {
                float alpha = 0.48f + Mathf.PingPong(pulseTime, 0.52f);
                Color c = glowImage.color;
                c.a = alpha;
                glowImage.color = c;
            }
            // Soft breathe on idle current node (skip while hovered/pressed)
            if (targetScale == baseScale)
                desired = baseScale * (1f + Mathf.Sin(pulseTime * 1.55f) * 0.115f);
        }

        transform.localScale = Vector3.Lerp(transform.localScale, desired, Time.deltaTime * transitionSpeed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && button.interactable)
        {
            targetScale = Vector3.one * hoverScale;
            CelestialVFXManager.Ensure()?.PlaySoftSpark(transform.position);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUiClick();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = baseScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (button != null && button.interactable)
        {
            targetScale = Vector3.one * pressScale;
            FeelFeedback.Ensure()?.UiClick();
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (button != null && button.interactable)
            targetScale = eventData.hovered.Contains(gameObject) ? baseScale * hoverScale : baseScale;
    }

    private void Awake()
{
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (button == null) button = GetComponent<Button>();
        if (image == null) image = GetComponent<Image>();
        if (image != null) image.alphaHitTestMinimumThreshold = 0.5f;
        
        if (glowImage == null)
        {
            Transform glow = transform.Find("Glow");
            if (glow != null) glowImage = glow.GetComponent<Image>();
        }
        
        if (label == null) label = GetComponentInChildren<TextMeshProUGUI>();
        
        if (starIndicators == null || starIndicators.Length == 0)
        {
            Transform stars = transform.Find("Stars");
            if (stars != null)
            {
                starIndicators = new GameObject[stars.childCount];
                for (int i = 0; i < stars.childCount; i++)
                {
                    starIndicators[i] = stars.GetChild(i).gameObject;
                }
            }
        }
    }
}
