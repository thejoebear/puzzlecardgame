using UnityEngine;
using TMPro;
using System.Collections;

/// <summary>
/// Lightweight toast for map gates, tips, and soft guidance. No prefab required.
/// </summary>
public class PlayFeedbackToast : MonoBehaviour
{
    public static PlayFeedbackToast Instance { get; private set; }

    private TextMeshProUGUI label;
    private CanvasGroup canvasGroup;
    private Coroutine hideRoutine;

    public static PlayFeedbackToast Ensure()
    {
        if (Instance != null) return Instance;

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return null;

        GameObject go = new GameObject("PlayFeedbackToast", typeof(RectTransform), typeof(CanvasGroup), typeof(PlayFeedbackToast));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.12f);
        rt.anchorMax = new Vector2(0.5f, 0.12f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        // Tall enough for two-line first-session coaching without clipping.
        rt.sizeDelta = new Vector2(760f, 78f);
        rt.anchoredPosition = Vector2.zero;

        GameObject bg = new GameObject("Bg", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        bg.transform.SetParent(go.transform, false);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        UnityEngine.UI.Image img = bg.GetComponent<UnityEngine.UI.Image>();
        img.color = new Color(0.03f, 0.06f, 0.14f, 0.92f);
        img.raycastTarget = false;

        GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(16f, 8f);
        textRt.offsetMax = new Vector2(-16f, -8f);

        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 21f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = true;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        PlayFeedbackToast toast = go.GetComponent<PlayFeedbackToast>();
        toast.label = tmp;
        toast.canvasGroup = go.GetComponent<CanvasGroup>();
        toast.canvasGroup.blocksRaycasts = false;
        Instance = toast;
        go.SetActive(false);
        return toast;
    }

    public void Show(string message, float seconds = 3.2f)
    {
        if (string.IsNullOrEmpty(message) || label == null) return;
        label.text = message;

        // Landscape: sit a bit higher so toasts clear the tableau footprint
        RectTransform rt = transform as RectTransform;
        if (rt != null)
        {
            bool landscape = Screen.width > Screen.height;
            float yAnchor = landscape ? 0.3f : 0.18f;
            rt.anchorMin = new Vector2(0.5f, yAnchor);
            rt.anchorMax = new Vector2(0.5f, yAnchor);
            // Tall enough for two-line first-session coaching; keep #3 landscape width.
            rt.sizeDelta = new Vector2(landscape ? 680f : 740f, landscape ? 70f : 74f);
            if (label != null) label.fontSize = landscape ? 18.5f : 21f;
        }

        gameObject.SetActive(true);
        canvasGroup.alpha = 0f;

        if (hideRoutine != null) StopCoroutine(hideRoutine);
        hideRoutine = StartCoroutine(ShowThenHide(seconds));
    }

    private IEnumerator ShowThenHide(float seconds)
    {
        float t = 0f;
        while (t < 0.1f)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(t / 0.1f);
            yield return null;
        }
        canvasGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(seconds);
        t = 0f;
        while (t < 0.2f)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, t / 0.2f);
            yield return null;
        }
        gameObject.SetActive(false);
        hideRoutine = null;
    }
}
