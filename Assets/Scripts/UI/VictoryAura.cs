using UnityEngine;
using UnityEngine.UI;

public class VictoryAura : MonoBehaviour
{
    [Header("Rotation")]
    public float rotateSpeed = 34.0f;

    [Header("Pulsing")]
    public float pulseSpeed = 1.2f;
    public float minScale = 0.85f;
    public float maxScale = 1.42f;
    public float baseScale = 1.0f;

    [Header("Fading")]
    public float fadeSpeed = 2.8f;
    private Image auraImage;
    private float targetAlpha = 0.66f;

    void Awake()
    {
        auraImage = GetComponent<Image>();
        if (auraImage != null)
        {
            Color c = auraImage.color;
            c.a = 0;
            auraImage.color = c;
        }
    }

    void OnEnable()
    {
        transform.localScale = Vector3.one * baseScale;
        if (auraImage == null) return;
        if (AccessibilitySettings.ReducedMotion)
        {
            Color c = auraImage.color;
            c.a = targetAlpha;
            auraImage.color = c;
            return;
        }
        StartCoroutine(FadeIn());
    }

    void Update()
    {
        if (AccessibilitySettings.ReducedMotion)
        {
            transform.localScale = Vector3.one * baseScale;
            return;
        }

        // Rotation
        transform.Rotate(0, 0, rotateSpeed * Time.unscaledDeltaTime);

        // Pulse
        float s = Mathf.Lerp(minScale, maxScale, (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1.0f) / 2.0f);
        transform.localScale = new Vector3(s, s, 1) * baseScale;
    }

    private System.Collections.IEnumerator FadeIn()
    {
        if (auraImage == null) yield break;
        float elapsed = 0;
        Color c = auraImage.color;
        // Fade uses unscaled time so pause menus don't stall the aura.
        while (elapsed < 1.0f)
        {
            elapsed += Time.unscaledDeltaTime * fadeSpeed;
            c.a = Mathf.Lerp(0, targetAlpha, elapsed);
            auraImage.color = c;
            yield return null;
        }
    }
}
