using UnityEngine;
using TMPro;
using System.Collections;

/// <summary>
/// Mid-play combo readout — numeric only (no celebration-panel copy).
/// Owned by juice PR #7; celebration UX copy lives on PR #9.
/// </summary>
public class ComboBannerJuice : MonoBehaviour
{
    public static ComboBannerJuice Instance { get; private set; }

    private TextMeshProUGUI _label;
    private CanvasGroup _group;
    private Coroutine _routine;

    public static ComboBannerJuice Ensure()
    {
        if (Instance != null) return Instance;
        Instance = FindFirstObjectByType<ComboBannerJuice>();
        if (Instance != null) return Instance;

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return null;

        var go = new GameObject("ComboBannerJuice", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(canvas.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.72f);
        rt.anchorMax = new Vector2(0.5f, 0.72f);
        rt.sizeDelta = new Vector2(280f, 56f);

        var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        Instance = go.AddComponent<ComboBannerJuice>();
        Instance._group = go.GetComponent<CanvasGroup>();
        Instance._group.alpha = 0f;
        Instance._group.blocksRaycasts = false;
        Instance._label = textGo.GetComponent<TextMeshProUGUI>();
        Instance._label.alignment = TextAlignmentOptions.Center;
        Instance._label.fontSize = 42f;
        Instance._label.fontStyle = FontStyles.Bold;
        Instance._label.color = new Color(1f, 0.92f, 0.55f, 1f);
        Instance._label.text = "";
        return Instance;
    }

    public void ShowCombo(int step)
    {
        if (step < 1) return;
        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        ComboBannerPulse.Play(transform.position);
        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(ShowRoutine(step));
    }

    public void ShowClearStreak(int step)
    {
        // Same numeric language — clear streaks are mid-play juice, not panel copy.
        ShowCombo(step + 1);
    }

    private IEnumerator ShowRoutine(int step)
    {
        int display = step + 1; // step 0 = first land; banner shows from 2×
        _label.text = $"×{display}";
        _label.fontSize = 40f + Mathf.Min(step, 4) * 4f;
        _group.alpha = 0f;
        transform.localScale = Vector3.one * 0.8f;

        float elapsed = 0f;
        while (elapsed < 0.22f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / 0.22f;
            float ease = 1f + 1.70158f * Mathf.Pow(t - 1f, 3f) + 1.70158f * Mathf.Pow(t - 1f, 2f);
            _group.alpha = Mathf.Clamp01(t * 1.4f);
            transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.08f, Mathf.Clamp01(ease));
            yield return null;
        }

        transform.localScale = Vector3.one;
        yield return new WaitForSecondsRealtime(0.55f + Mathf.Min(step, 3) * 0.08f);

        elapsed = 0f;
        while (elapsed < 0.28f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / 0.28f;
            _group.alpha = 1f - t;
            transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 1.12f, t);
            yield return null;
        }
        _group.alpha = 0f;
        _routine = null;
    }
}
