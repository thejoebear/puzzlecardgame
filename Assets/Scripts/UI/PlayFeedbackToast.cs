using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Lightweight toast for ability casts, coin gates, and soft guidance. No prefab required.
/// Queues brief follow-ups so economy tips aren't stomped mid-hand.
/// </summary>
public class PlayFeedbackToast : MonoBehaviour
{
    public static PlayFeedbackToast Instance { get; private set; }

    private TextMeshProUGUI label;
    private CanvasGroup canvasGroup;
    private UnityEngine.UI.Image background;
    private Coroutine hideRoutine;
    private readonly Queue<(string message, float seconds)> queue = new Queue<(string, float)>();
    private const int MaxQueued = 4;
    private static readonly Color BgNeutral = new Color(0.05f, 0.08f, 0.16f, 0.88f);
    private static readonly Color BgRefund = new Color(0.06f, 0.16f, 0.10f, 0.90f);
    private static readonly Color BgRefuse = new Color(0.18f, 0.07f, 0.08f, 0.90f);
    private static readonly Color BgEarn = new Color(0.14f, 0.12f, 0.05f, 0.90f);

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
        img.color = BgNeutral;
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
        toast.background = img;
        Instance = toast;
        go.SetActive(false);
        return toast;
    }

    public void Show(string message, float seconds = 3.2f, bool urgent = false)
    {
        if (string.IsNullOrEmpty(message) || label == null) return;

        // Urgent (refunds / refuse) replaces the current strip so failed casts feel instant.
        if (urgent && gameObject.activeSelf && hideRoutine != null)
        {
            if (hideRoutine != null) StopCoroutine(hideRoutine);
            hideRoutine = null;
            queue.Clear();
            ShowImmediate(message, seconds);
            return;
        }

        // If a toast is already up, queue so mid-hand economy beats aren't lost.
        if (gameObject.activeSelf && hideRoutine != null)
        {
            // Skip exact duplicates already waiting / showing.
            if (label.text == message) return;
            foreach (var item in queue)
            {
                if (item.message == message) return;
            }
            if (queue.Count >= MaxQueued)
            {
                // Drop the oldest soft tip so newer economy beats still land.
                queue.Dequeue();
            }
            queue.Enqueue((message, seconds));
            return;
        }

        ShowImmediate(message, seconds);
    }

    private void ShowImmediate(string message, float seconds)
    {
        label.text = message;
        if (background != null)
            background.color = ToneFor(message);

        RectTransform rt = transform as RectTransform;
        if (rt != null)
        {
            bool landscape = Screen.width > Screen.height;
            float yAnchor = landscape ? 0.18f : 0.12f;
            rt.anchorMin = new Vector2(0.5f, yAnchor);
            rt.anchorMax = new Vector2(0.5f, yAnchor);
            // Tall enough for two-line first-session coaching; keep #3 landscape width.
            rt.sizeDelta = new Vector2(landscape ? 680f : 740f, landscape ? 70f : 74f);
            if (label != null) label.fontSize = landscape ? 18.5f : 21f;
        }

        gameObject.SetActive(true);
        canvasGroup.alpha = 0f;

        if (hideRoutine != null) StopCoroutine(hideRoutine);
        hideRoutine = StartCoroutine(HideAfter(seconds));
    }

    private static Color ToneFor(string message)
    {
        if (string.IsNullOrEmpty(message)) return BgNeutral;
        string m = message.ToLowerInvariant();
        if (m.Contains("need ") || m.Contains(" short") || m.Contains("out of")
            || m.Contains("now — stake") || m.Contains("slip costs") || m.Contains("stake floor")
            || m.Contains("last move to keep") || m.Contains("moves to keep"))
            return BgRefuse;
        if (m.Contains("refund"))
            return BgRefund;
        // Cast spend lines use (−N) — keep them neutral even when they cite wallet.
        // Stake-loss uses −Nc without the cast parentheses.
        if (m.Contains("(−"))
            return BgNeutral;
        if (m.StartsWith("+") || m.StartsWith("almost") || m.Contains("banked") || m.Contains("paid off")
            || m.Contains("broke even") || m.Contains("stake held") || m.Contains("wallet ")
            || m.Contains("ready (") || m.Contains("back in coins") || m.Contains("tops ready")
            || m.Contains("more for sight") || m.Contains("more for pull") || m.Contains("more for nebula")
            || m.Contains("protects ") || m.Contains("still protecting") || m.Contains("bought time")
            || m.Contains("free stacks paid off"))
            return BgEarn;
        return BgNeutral;
    }

    private IEnumerator HideAfter(float seconds)
    {
        // Fade in, dwell, fade out — single coroutine so queue handoff can't stop itself.
        float fadeIn = 0.12f;
        float t = 0f;
        while (t < fadeIn)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(t / fadeIn);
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

        hideRoutine = null;
        if (queue.Count > 0)
        {
            var next = queue.Dequeue();
            ShowImmediate(next.message, next.seconds);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
