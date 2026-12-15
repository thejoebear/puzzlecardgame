using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

public class UIButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Scaling Settings")]
    public float hoverScale = 1.06f;
    public float clickScale = 0.94f;
    public float transitionDuration = 0.08f;

    [Header("Color Settings")]
    public float hoverBrightenFactor = 1.2f;
    public bool useColorTint = true;

    [Header("Pulse Settings")]
    public bool pulseOnEnable = false;
    public float pulseScaleAmount = 0.06f;
    public float pulseSpeed = 2.3f;

    private Vector3 originalScale;
    private Vector3 originalLocalPos;
    private Color originalColor;
    private Image targetImage;
    private Coroutine scaleCoroutine;
    private Coroutine pulseCoroutine;
    private Coroutine shakeCoroutine;
    private bool isPulsing = false;
    private bool isHovered = false;
    private bool isAffordable = true;

    void Awake()
    {
        originalScale = transform.localScale;
        originalLocalPos = transform.localPosition;
        targetImage = GetComponent<Image>();
        if (targetImage != null) originalColor = targetImage.color;
    }

    /// <summary>
    /// Dim unaffordable ability buttons so coin cost affordance reads at a glance.
    /// </summary>
    public void SetAffordable(bool affordable)
    {
        isAffordable = affordable;
        if (targetImage == null) return;

        if (affordable)
        {
            if (!isHovered) targetImage.color = originalColor;
        }
        else
        {
            Color dim = originalColor;
            dim.a = Mathf.Min(originalColor.a, 0.45f);
            dim.r *= 0.55f;
            dim.g *= 0.55f;
            dim.b *= 0.65f;
            targetImage.color = dim;
            SetPulse(false);
        }
    }

    /// <summary>Lilac wash while Nebula's free-stack window is running on this button.</summary>
    public void SetNebulaActiveTint(bool active)
    {
        if (targetImage == null) return;
        if (active)
        {
            Color lilac = originalColor;
            lilac.r = Mathf.Lerp(originalColor.r, 0.72f, 0.55f);
            lilac.g = Mathf.Lerp(originalColor.g, 0.48f, 0.45f);
            lilac.b = Mathf.Lerp(originalColor.b, 1f, 0.7f);
            lilac.a = originalColor.a;
            targetImage.color = lilac;
        }
        else if (isAffordable && !isHovered)
        {
            targetImage.color = originalColor;
        }
    }

    /// <summary>Warm dim when 1–2 coins short of a useful cast (category clear away).</summary>
    public void SetNearMissWarm(bool nearMiss)
    {
        if (targetImage == null || isAffordable || isHovered) return;
        if (!nearMiss) return;

        Color warm = originalColor;
        warm.r = Mathf.Min(1f, originalColor.r * 0.75f + 0.35f);
        warm.g = Mathf.Min(1f, originalColor.g * 0.55f + 0.22f);
        warm.b = originalColor.b * 0.45f;
        warm.a = 0.72f;
        targetImage.color = warm;
    }

    void OnEnable()
    {
        transform.localPosition = originalLocalPos;
        if (AccessibilitySettings.ReducedMotion)
        {
            SetPulse(false);
            return;
        }
        if (pulseOnEnable) SetPulse(true);
    }

    void OnDisable()
    {
        SetPulse(false);
        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
            shakeCoroutine = null;
        }
        transform.localScale = originalScale;
        transform.localPosition = originalLocalPos;
        if (targetImage != null) targetImage.color = originalColor;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (AccessibilitySettings.ReducedMotion) return;
        isHovered = true;
        DoScale(originalScale * hoverScale);
        if (useColorTint && targetImage != null && isAffordable)
        {
            targetImage.color = originalColor * hoverBrightenFactor;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        DoScale(originalScale);
        if (useColorTint && targetImage != null)
        {
            if (isAffordable) targetImage.color = originalColor;
            else SetAffordable(false);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (AccessibilitySettings.ReducedMotion) return;
        DoScale(originalScale * clickScale);
        FeelFeedback.Ensure()?.UiClick();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        DoScale(isHovered ? originalScale * hoverScale : originalScale);
    }

    public void SetPulse(bool active)
    {
        if (active && AccessibilitySettings.ReducedMotion) active = false;
        if (active == isPulsing) return;
        isPulsing = active;

        if (isPulsing)
        {
            if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
            pulseCoroutine = StartCoroutine(PulseRoutine());
        }
        else
        {
            if (pulseCoroutine != null)
            {
                StopCoroutine(pulseCoroutine);
                pulseCoroutine = null;
            }
            if (!isHovered) transform.localScale = originalScale;
        }
    }

    private void DoScale(Vector3 targetScale)
    {
        if (scaleCoroutine != null) StopCoroutine(scaleCoroutine);
        scaleCoroutine = StartCoroutine(ScaleRoutine(targetScale));
    }

    public void Shake()
    {
        if (AccessibilitySettings.ReducedMotion) return;
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeRoutine());
    }

    private IEnumerator ShakeRoutine()
    {
        float elapsed = 0;
        float duration = 0.25f;
        float magnitude = 5f;
        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;
            transform.localPosition = originalLocalPos + new Vector3(x, y, 0f);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.localPosition = originalLocalPos;
        shakeCoroutine = null;
    }

    private IEnumerator ScaleRoutine(Vector3 targetScale)
    {
        Vector3 startScale = transform.localScale;
        float elapsed = 0;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(startScale, targetScale, elapsed / transitionDuration);
            yield return null;
        }
        transform.localScale = targetScale;
    }

    private IEnumerator PulseRoutine()
    {
        while (isPulsing)
        {
            if (!isHovered)
            {
                float wave = Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f;
                transform.localScale = originalScale * (1.0f + wave * pulseScaleAmount);
            }
            yield return null;
        }
    }
}
