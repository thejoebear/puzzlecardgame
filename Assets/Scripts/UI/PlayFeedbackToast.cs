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
        rt.sizeDelta = new Vector2(720f, 64f);
        rt.anchoredPosition = Vector2.zero;

        GameObject bg = new GameObject("Bg", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        bg.transform.SetParent(go.transform, false);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        UnityEngine.UI.Image img = bg.GetComponent<UnityEngine.UI.Image>();
        img.color = new Color(0.05f, 0.08f, 0.16f, 0.88f);
        img.raycastTarget = false;

        GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(16f, 8f);
        textRt.offsetMax = new Vector2(-16f, -8f);

        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 22f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = true;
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
            float yAnchor = landscape ? 0.18f : 0.12f;
            rt.anchorMin = new Vector2(0.5f, yAnchor);
            rt.anchorMax = new Vector2(0.5f, yAnchor);
            rt.sizeDelta = new Vector2(landscape ? 640f : 720f, landscape ? 56f : 64f);
            if (label != null) label.fontSize = landscape ? 20f : 22f;
        }

        gameObject.SetActive(true);
        canvasGroup.alpha = 0f;

        if (hideRoutine != null) StopCoroutine(hideRoutine);
        hideRoutine = StartCoroutine(ShowThenHide(seconds));
    }

    private IEnumerator ShowThenHide(float seconds)
    {
        float t = 0f;
        while (t < 0.12f)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(t / 0.12f);
            yield return null;
        }
        canvasGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(seconds);
        t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, t / 0.35f);
            yield return null;
        }
        gameObject.SetActive(false);
        hideRoutine = null;
    }
}
