using UnityEngine;
using TMPro;
using System.Collections;

public class MoveCountRoller : MonoBehaviour
{
    [Header("Components")]
    public TextMeshProUGUI moveText;

    [Header("Animation Settings")]
    // Timing from playability #3; label format from celebration vocabulary
    public float rollDuration = 0.36f;
    public float finalPopAmount = 1.46f;
    public float popDuration = 0.22f;
    public string labelFormat;

    void Awake()
    {
        // Default to celebration vocabulary; Victory Present may replace with star-band MoveFormat
        if (string.IsNullOrEmpty(labelFormat))
            labelFormat = CelebrationCopy.MoveFormatFallback;
    }

    public void RollTo(int targetValue)
    {
        if (moveText == null) moveText = GetComponent<TextMeshProUGUI>();
        if (moveText == null) return;

        StopAllCoroutines();
        if (AccessibilitySettings.ReducedMotion)
        {
            moveText.text = string.Format(labelFormat, targetValue);
            moveText.transform.localScale = Vector3.one;
            return;
        }
        StartCoroutine(RollRoutine(targetValue));
    }

    private IEnumerator RollRoutine(int targetValue)
    {
        float elapsed = 0;
        int lastTicked = -1;

        while (elapsed < rollDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / rollDuration;

            // Out-cubic easing
            t = 1f - Mathf.Pow(1f - t, 3);

            int currentValue = Mathf.RoundToInt(Mathf.Lerp(0, targetValue, t));
            moveText.text = string.Format(labelFormat, currentValue);

            if (currentValue != lastTicked && currentValue > 0 && currentValue % 5 == 0)
            {
                lastTicked = currentValue;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayUiClick();
            }

            yield return null;
        }

        moveText.text = string.Format(labelFormat, targetValue);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayStarPop();

        // Final pop effect
        yield return StartCoroutine(PopRoutine());
    }

    private IEnumerator PopRoutine()
    {
        if (AccessibilitySettings.ReducedMotion)
        {
            moveText.transform.localScale = Vector3.one;
            yield break;
        }

        float elapsed = 0;
        Vector3 originalScale = Vector3.one;

        while (elapsed < popDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / popDuration;
            float s = 1.0f + Mathf.Sin(t * Mathf.PI) * (finalPopAmount - 1.0f);
            moveText.transform.localScale = originalScale * s;
            yield return null;
        }

        moveText.transform.localScale = originalScale;
    }
}
