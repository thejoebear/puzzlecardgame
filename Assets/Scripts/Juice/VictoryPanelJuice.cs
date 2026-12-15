using UnityEngine;
using System.Collections;

/// <summary>
/// Scales/fades the victory panel in with a soft celestial pop. Visual only.
/// </summary>
public class VictoryPanelJuice : MonoBehaviour
{
    public float popScale = 1.08f;
    public float duration = 0.45f;

    void OnEnable()
    {
        StopAllCoroutines();
        StartCoroutine(PopIn());
    }

    private IEnumerator PopIn()
    {
        RectTransform rt = transform as RectTransform;
        Vector3 end = Vector3.one;
        Vector3 start = end * 0.86f;
        transform.localScale = start;

        CanvasGroup cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Ease out back
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float eased = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
            transform.localScale = Vector3.LerpUnclamped(start, end * popScale, Mathf.Min(eased, 1.15f));
            if (eased > 1f)
                transform.localScale = Vector3.Lerp(end * popScale, end, (eased - 1f) / 0.15f);
            cg.alpha = Mathf.SmoothStep(0f, 1f, t);
            yield return null;
        }

        transform.localScale = end;
        cg.alpha = 1f;
    }

    public static void EnsureOn(GameObject panel)
    {
        if (panel == null) return;
        if (panel.GetComponent<VictoryPanelJuice>() == null)
            panel.AddComponent<VictoryPanelJuice>();
    }
}
