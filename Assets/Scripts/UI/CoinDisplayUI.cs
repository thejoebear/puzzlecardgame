using UnityEngine;
using TMPro;
using System.Collections;

public class CoinDisplayUI : MonoBehaviour
{
    public TextMeshProUGUI coinText;

    private Coroutine popRoutine;
    private Color baseColor = Color.white;

    void Awake()
    {
        if (coinText != null) baseColor = coinText.color;
    }

    void OnEnable()
    {
        Refresh();
    }

    public void Refresh(bool animate = false)
    {
        if (coinText == null || ProgressionManager.Instance == null) return;

        coinText.text = ProgressionManager.Instance.GetCoins().ToString();
        if (animate)
        {
            if (popRoutine != null) StopCoroutine(popRoutine);
            popRoutine = StartCoroutine(PopRoutine());
        }
    }

    private IEnumerator PopRoutine()
    {
        Transform t = coinText.transform;
        Vector3 baseScale = Vector3.one;
        Color flash = new Color(1f, 0.95f, 0.45f, 1f);
        float dur = 0.28f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / dur);
            t.localScale = baseScale * (1f + 0.2f * Mathf.Sin(u * Mathf.PI));
            coinText.color = Color.Lerp(flash, baseColor, u);
            yield return null;
        }
        t.localScale = baseScale;
        coinText.color = baseColor;
        popRoutine = null;
    }
}
