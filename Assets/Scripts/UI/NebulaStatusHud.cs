using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Runtime Nebula status strip so the free-stack window stays readable mid-hand.
/// No prefab required — attaches under the active Canvas.
/// </summary>
public class NebulaStatusHud : MonoBehaviour
{
    public static NebulaStatusHud Instance { get; private set; }

    private TextMeshProUGUI label;
    private CanvasGroup canvasGroup;
    private Image accent;

    public static NebulaStatusHud Ensure()
    {
        if (Instance != null) return Instance;

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return null;

        GameObject go = new GameObject("NebulaStatusHud", typeof(RectTransform), typeof(CanvasGroup), typeof(NebulaStatusHud));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.92f);
        rt.anchorMax = new Vector2(0.5f, 0.92f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(420f, 40f);
        rt.anchoredPosition = Vector2.zero;

        GameObject bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(go.transform, false);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image img = bg.GetComponent<Image>();
        img.color = new Color(0.18f, 0.08f, 0.32f, 0.82f);
        img.raycastTarget = false;

        GameObject accentGo = new GameObject("Accent", typeof(RectTransform), typeof(Image));
        accentGo.transform.SetParent(go.transform, false);
        RectTransform accentRt = accentGo.GetComponent<RectTransform>();
        accentRt.anchorMin = new Vector2(0f, 0f);
        accentRt.anchorMax = new Vector2(0f, 1f);
        accentRt.pivot = new Vector2(0f, 0.5f);
        accentRt.sizeDelta = new Vector2(6f, 0f);
        accentRt.anchoredPosition = Vector2.zero;
        Image accentImg = accentGo.GetComponent<Image>();
        accentImg.color = new Color(0.72f, 0.45f, 1f, 1f);
        accentImg.raycastTarget = false;

        GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(14f, 4f);
        textRt.offsetMax = new Vector2(-10f, -4f);

        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 18f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.92f, 0.85f, 1f, 1f);
        tmp.raycastTarget = false;

        NebulaStatusHud hud = go.GetComponent<NebulaStatusHud>();
        hud.label = tmp;
        hud.canvasGroup = go.GetComponent<CanvasGroup>();
        hud.canvasGroup.blocksRaycasts = false;
        hud.accent = accentImg;
        Instance = hud;
        go.SetActive(false);
        return hud;
    }

    private int lastMoves = -1;
    private int lastProtectStake = -1;

    public void Refresh(bool active, int movesRemaining, int protectStake = 0, int protectStars = 0, int windowSize = 0)
    {
        if (!active || movesRemaining <= 0)
        {
            lastMoves = -1;
            lastProtectStake = -1;
            gameObject.SetActive(false);
            return;
        }

        int window = windowSize > 0 ? windowSize : AbilityEconomy.NebulaMovesDefault;

        bool landscape = Screen.width > Screen.height;
        RectTransform rt = transform as RectTransform;
        if (rt != null)
        {
            // Sit under the readable header band / above the board; leave room for notches.
            float y = landscape ? 0.84f : 0.90f;
            rt.anchorMin = new Vector2(0.5f, y);
            rt.anchorMax = new Vector2(0.5f, y);
            rt.sizeDelta = new Vector2(landscape ? 400f : 440f, landscape ? 36f : 40f);
            if (label != null) label.fontSize = landscape ? 16f : 18f;
        }

        string moveWord = movesRemaining == 1 ? "free move" : "free moves";
        if (label != null)
        {
            // Soft stake reminder while the free-stack window is buying time.
            if (protectStars >= 2 && protectStake > 0)
            {
                label.text = movesRemaining <= 1
                    ? $"Nebula · last free move · protects {protectStake}c"
                    : $"Nebula · {movesRemaining} {moveWord} · protects {protectStake}c";
            }
            else
            {
                label.text = movesRemaining <= 1
                    ? "Nebula · last free move · stacks ignore topic"
                    : $"Nebula · {movesRemaining} {moveWord} · stacks ignore topic";
            }
        }

        // Accent width tracks remaining window so the countdown reads at a glance.
        if (accent != null)
        {
            RectTransform accentRt = accent.rectTransform;
            float frac = Mathf.Clamp01(movesRemaining / (float)window);
            accentRt.sizeDelta = new Vector2(6f + 40f * frac, 0f);
            accent.color = movesRemaining <= 1
                ? new Color(1f, 0.55f, 0.75f, 1f)
                : new Color(0.72f, 0.45f, 1f, 1f);
        }

        // Punch on cast appear, countdown ticks, and stake-protect changes (e.g. stock cost a star).
        bool appeared = lastMoves < 0;
        bool ticked = lastMoves > 0 && movesRemaining < lastMoves;
        bool stakeSlipped = lastProtectStake >= 0 && protectStake >= 0 && protectStake < lastProtectStake;
        if ((appeared || ticked || stakeSlipped) && label != null)
            StartCoroutine(TickPunch());

        lastMoves = movesRemaining;
        lastProtectStake = protectStake;
        gameObject.SetActive(true);
        if (canvasGroup != null) canvasGroup.alpha = 1f;
    }

    void Update()
    {
        if (!gameObject.activeSelf || accent == null) return;
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 3.2f);
        Color c = accent.color;
        c.a = pulse;
        accent.color = c;
    }

    private System.Collections.IEnumerator TickPunch()
    {
        RectTransform rt = transform as RectTransform;
        if (rt == null) yield break;
        Vector3 baseScale = Vector3.one;
        float dur = 0.22f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / dur);
            rt.localScale = baseScale * (1f + 0.08f * Mathf.Sin(u * Mathf.PI));
            yield return null;
        }
        rt.localScale = baseScale;
    }
}
