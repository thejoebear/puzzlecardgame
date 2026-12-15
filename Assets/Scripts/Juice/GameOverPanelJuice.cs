using UnityEngine;
using System.Collections;

/// <summary>
/// Soft settle-in for the game over panel — muted, not celebratory.
/// </summary>
public class GameOverPanelJuice : MonoBehaviour
{
    public float duration = 0.4f;

    void OnEnable()
    {
        StopAllCoroutines();
        StartCoroutine(SettleIn());
    }

    private IEnumerator SettleIn()
    {
        Vector3 end = Vector3.one;
        transform.localScale = end * 1.04f;

        CanvasGroup cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = t * t * (3f - 2f * t);
            transform.localScale = Vector3.Lerp(end * 1.04f, end, smooth);
            cg.alpha = smooth;
            yield return null;
        }

        transform.localScale = end;
        cg.alpha = 1f;
    }

    public static void EnsureOn(GameObject panel)
    {
        if (panel == null) return;
        if (panel.GetComponent<GameOverPanelJuice>() == null)
            panel.AddComponent<GameOverPanelJuice>();
    }
}
