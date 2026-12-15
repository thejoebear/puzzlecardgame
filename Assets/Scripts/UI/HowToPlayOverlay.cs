using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// First-run / settings-accessible rules primer. Built at runtime for landscape iOS.
/// </summary>
public class HowToPlayOverlay : MonoBehaviour
{
    public static HowToPlayOverlay Instance { get; private set; }

    private static readonly string[] Pages =
    {
        "<b>Celestial Solitaire</b>\n\nStack cards by <b>category</b> (Science, History, Mythology…), not by suit colour.\nEmpty columns accept any card. Same-category stacks drag together.",
        "<b>Foundations & clears</b>\n\nStart a foundation with rank 1 (START). Add that category in any order.\nA full category clears from a foundation — or as a pure run at the bottom of a column — and unlocks Atlas facts.",
        "<b>Stars, coins & abilities</b>\n\nFinish under the move targets for 3★ / 2★ / 1★. Stars earn Astral Coins.\nSpend coins on Astral Sight, Gravitational Pull, and Nebula. Failed casts refund.",
        "<b>Levels & Daily Archive</b>\n\nCampaign nodes remix mystery cards, column caps, and locked foundations. Beat each constellation boss to open the next map page.\nDaily Archive is one shared puzzle per day — streak clears earn bonus coins, but an uncleared streak dies at local midnight (menu clocks and midday→dusk→evening nudges will warn you). About one day in seven is <b>The Void</b> (Tight / Fog / Deep): no foundations; clear only as pure column runs. Pull is sealed; Nebula and Sight keep you alive. Menu/settings name Void eve and the next flavor in Nd."
    };

    private TextMeshProUGUI body;
    private TextMeshProUGUI pageLabel;
    private int pageIndex;
    private System.Action onClosed;

    public static HowToPlayOverlay Ensure()
    {
        if (Instance != null) return Instance;

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return null;

        GameObject root = new GameObject("HowToPlayOverlay", typeof(RectTransform), typeof(Image), typeof(HowToPlayOverlay));
        root.transform.SetParent(canvas.transform, false);
        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image dim = root.GetComponent<Image>();
        dim.color = new Color(0.02f, 0.04f, 0.1f, 0.82f);
        dim.raycastTarget = true;

        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root.transform, false);
        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(780f, 420f);
        panelRt.anchoredPosition = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.22f, 0.98f);

        HowToPlayOverlay overlay = root.GetComponent<HowToPlayOverlay>();
        overlay.body = CreateText(panel.transform, "Body", new Vector2(0.5f, 0.58f), new Vector2(700f, 260f), 24f, TextAlignmentOptions.TopLeft);
        overlay.pageLabel = CreateText(panel.transform, "Page", new Vector2(0.5f, 0.14f), new Vector2(200f, 36f), 18f, TextAlignmentOptions.Center);

        CreateButton(panel.transform, "Back", new Vector2(0.22f, 0.14f), "BACK", () => overlay.Back());
        CreateButton(panel.transform, "Close", new Vector2(0.5f, 0.14f), "GOT IT", () => overlay.Close());
        CreateButton(panel.transform, "Next", new Vector2(0.78f, 0.14f), "NEXT", () => overlay.Next());

        Instance = overlay;
        root.SetActive(false);
        return overlay;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, Vector2 anchor, Vector2 size, float font, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = font;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.enableWordWrapping = true;
        tmp.richText = true;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void CreateButton(Transform parent, string name, Vector2 anchor, string label, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.sizeDelta = new Vector2(140f, 48f);
        rt.anchoredPosition = Vector2.zero;
        go.GetComponent<Image>().color = new Color(0.25f, 0.45f, 0.75f, 1f);
        Button btn = go.GetComponent<Button>();
        btn.onClick.AddListener(onClick);

        GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        RectTransform trt = textGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 20f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
    }

    public void Show(bool markSeen = true, System.Action closed = null)
    {
        onClosed = closed;
        pageIndex = 0;
        Refresh();
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (markSeen && ProgressionManager.Instance != null)
            ProgressionManager.Instance.MarkTipSeen("howto_v1");
    }

    public static bool ShouldAutoShow()
    {
        return ProgressionManager.Instance == null || !ProgressionManager.Instance.HasSeenTip("howto_v1");
    }

    private void Refresh()
    {
        pageIndex = Mathf.Clamp(pageIndex, 0, Pages.Length - 1);
        if (body != null)
        {
            string text = Pages[pageIndex];
            // Last page: live calendar beat so HowToPlay matches menu anxiety.
            if (pageIndex == Pages.Length - 1)
            {
                string voidTease = DailyRetentionCopy.UpcomingVoidTease();
                if (!string.IsNullOrEmpty(voidTease))
                    text += $"\n\nRight now: <b>{voidTease}</b>.";
                else if (DailyChallengeManager.DaysUntilNextVoid() > 0)
                    text += $"\n\nNext Void in {DailyChallengeManager.DaysUntilNextVoid()}d.";
            }
            body.text = text;
        }
        if (pageLabel != null) pageLabel.text = $"{pageIndex + 1} / {Pages.Length}";
    }

    private void Next()
    {
        if (pageIndex >= Pages.Length - 1) { Close(); return; }
        pageIndex++;
        Refresh();
    }

    private void Back()
    {
        pageIndex = Mathf.Max(0, pageIndex - 1);
        Refresh();
    }

    public void Close()
    {
        gameObject.SetActive(false);
        onClosed?.Invoke();
        onClosed = null;
    }
}
