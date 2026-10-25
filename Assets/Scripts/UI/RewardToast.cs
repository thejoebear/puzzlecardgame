using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Lightweight top-of-screen toast for milestones, chests, and weekly rewards.
/// Creates its own canvas if none is assigned.
/// </summary>
public class RewardToast : MonoBehaviour
{
    public static RewardToast Instance;

    public TextMeshProUGUI toastText;
    public CanvasGroup canvasGroup;
    public float displaySeconds = 2.8f;

    private Coroutine activeRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureUi();
        HideImmediate();
    }

    public static void Show(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        if (Instance == null)
        {
            var go = new GameObject("RewardToast");
            Instance = go.AddComponent<RewardToast>();
            DontDestroyOnLoad(go);
        }
        Instance.ShowInternal(message);
    }

    private void ShowInternal(string message)
    {
        EnsureUi();
        if (toastText != null) toastText.text = message;
        if (activeRoutine != null) StopCoroutine(activeRoutine);
        activeRoutine = StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.gameObject.SetActive(true);
            float t = 0f;
            while (t < 0.2f)
            {
                t += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Clamp01(t / 0.2f);
                yield return null;
            }
            canvasGroup.alpha = 1f;
        }

        yield return new WaitForSecondsRealtime(displaySeconds);

        if (canvasGroup != null)
        {
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                canvasGroup.alpha = 1f - Mathf.Clamp01(t / 0.35f);
                yield return null;
            }
            canvasGroup.alpha = 0f;
            canvasGroup.gameObject.SetActive(false);
        }
        activeRoutine = null;
    }

    private void HideImmediate()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.gameObject.SetActive(false);
        }
    }

    private void EnsureUi()
    {
        if (toastText != null && canvasGroup != null) return;

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        Transform parent = canvas != null ? canvas.transform : transform;

        GameObject root = new GameObject("RewardToastPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        root.transform.SetParent(parent, false);
        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -48f);
        rt.sizeDelta = new Vector2(520f, 64f);

        var bg = root.GetComponent<Image>();
        bg.color = new Color(0.08f, 0.1f, 0.18f, 0.92f);
        bg.raycastTarget = false;

        canvasGroup = root.GetComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        GameObject textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(root.transform, false);
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(16f, 8f);
        textRt.offsetMax = new Vector2(-16f, -8f);

        toastText = textGo.AddComponent<TextMeshProUGUI>();
        toastText.alignment = TextAlignmentOptions.Center;
        toastText.fontSize = 26f;
        toastText.color = new Color(1f, 0.92f, 0.7f, 1f);
        toastText.text = "";
        toastText.raycastTarget = false;
    }
}
