using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class VictoryStarIgnition : MonoBehaviour
{
    [Header("Components")]
    public Image[] starIcons;

    [Header("Visual Settings")]
    public Color inactiveColor = new Color(0.2f, 0.2f, 0.2f, 0.6f);
    public Color activeColor = new Color(1.0f, 0.9f, 0.4f, 1.0f); // Celestial Gold
    public float initialDelay = 0f;
    public float delayBetweenStars = 0.13f;
    public float scalePopAmount = 5.35f;
    public float popDuration = 0.3f;

    public void IgniteStars(int starCount)
    {
        if (starIcons == null || starIcons.Length == 0) return;

        // Reset state
        for (int i = 0; i < starIcons.Length; i++)
        {
            if (starIcons[i] != null)
            {
                starIcons[i].color = inactiveColor;
                starIcons[i].transform.localScale = Vector3.one;
            }
        }
        
        StopAllCoroutines();
        if (AccessibilitySettings.ReducedMotion)
        {
            for (int i = 0; i < starIcons.Length; i++)
            {
                if (starIcons[i] == null) continue;
                bool earned = i < starCount;
                starIcons[i].color = earned ? activeColor : inactiveColor;
                starIcons[i].transform.localScale = Vector3.one;
            }
            return;
        }
        StartCoroutine(IgniteRoutine(starCount));
    }

    private IEnumerator IgniteRoutine(int starCount)
    {
        yield return new WaitForSecondsRealtime(initialDelay);

        for (int i = 0; i < starIcons.Length; i++)
        {
            if (starIcons[i] == null)
            {
                yield return new WaitForSeconds(delayBetweenStars);
                continue;
            }

            if (i < starCount)
            {
                // Star is earned
                StartCoroutine(AnimateStar(starIcons[i], true));
                
                // Play pop sound
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCardFlick(); // Use flick as a temp pop sound
            }
            else
            {
                // Missed star: brief dim thud so the gap between earned and lost reads
                if (starIcons[i] != null)
                    StartCoroutine(MissedStarThud(starIcons[i]));
            }

            yield return new WaitForSecondsRealtime(delayBetweenStars);
        }
    }

    private IEnumerator MissedStarThud(Image star)
    {
        star.color = inactiveColor;
        Vector3 baseScale = Vector3.one;
        float elapsed = 0f;
        float duration = 0.24f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float s = 1f - Mathf.Sin(t * Mathf.PI) * 0.14f;
            star.transform.localScale = baseScale * s;
            yield return null;
        }
        star.transform.localScale = baseScale;
    }

    private IEnumerator AnimateStar(Image star, bool isActive)
    {
        if (star == null) yield break;

        float elapsed = 0;
        Vector3 initialScale = Vector3.one;
        
        // Color transition
        star.color = activeColor;

        // Scale pop animation
        while (elapsed < popDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / popDuration;
            
            // Elastic pop curve
            float s = 1.0f + Mathf.Sin(t * Mathf.PI) * (scalePopAmount - 1.0f);
            star.transform.localScale = initialScale * s;
            
            yield return null;
        }
        
        star.transform.localScale = initialScale;
    }
}
