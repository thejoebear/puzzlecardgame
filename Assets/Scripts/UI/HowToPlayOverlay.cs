using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// First-run / settings-accessible rules primer. Built at runtime for landscape iOS.
/// First-run pages stay short and action-first; Settings can open the fuller primer.
/// </summary>
public class HowToPlayOverlay : MonoBehaviour
{
    public static HowToPlayOverlay Instance { get; private set; }

    /// <summary>First-session pages — teach the next tap, not the whole campaign.</summary>
    private static readonly string[] FirstRunPages =
    {
        "<b>Stack by topic</b>\n\nScience on Science, History on History — not suit colour.\nEmpty columns take any card.",
        "<b>Clear a category</b>\n\nPark a <b>START</b> on a foundation, then dump that topic in any order.\nFull set clears — Atlas facts unlock.",
        "<b>Stars → coins</b>\n\nBeat the move target for ★★★ → Astral Coins (Sight, Pull, Nebula).\nUndo is free. Tap <b>LET'S PLAY</b> when ready."
    };

    /// <summary>Full primer for Settings / return visits (keeps Daily mention out of first run).</summary>
    private static readonly string[] FullPages =
    {
        "<b>Celestial Solitaire</b>\n\nStack cards by <b>category</b> (Science, History, Mythology…), not by suit colour.\nEmpty columns accept any card. Same-category stacks drag together.",
        "<b>Foundations & clears</b>\n\nStart a foundation with rank 1 (START). Add that category in any order.\nA full category clears from a foundation — or as a pure run at the bottom of a column — and restores Eternal Atlas leaves. Open the Atlas journal to filter All/Restored/Sealed and tap a leaf to read it.",
        "<b>Stars, coins & abilities</b>\n\nFinish under the move targets for 3★ / 2★ / 1★. Stars earn Astral Coins.\nSpend coins on Astral Sight, Gravitational Pull, and Nebula. Failed casts refund.",
        "<b>Accessibility</b>\n\nOpen Settings for Reduced Motion, High Contrast, Text Size, and Haptics.\nEscape / Back closes Settings, then Pause, then opens Pause during a run."
    };

    private TextMeshProUGUI body;
    private TextMeshProUGUI pageLabel;
    private TextMeshProUGUI nextLabel;
    private TextMeshProUGUI closeLabel;
    private GameObject closeButton;
    private GameObject backButton;
    private string[] activePages = FirstRunPages;
    private int pageIndex;
    private System.Action onClosed;
    private bool firstRunMode;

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
        // Stretch with margins so landscape safe-area / notches keep copy readable.
        panelRt.anchorMin = new Vector2(0.08f, 0.12f);
        panelRt.anchorMax = new Vector2(0.92f, 0.88f);
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.22f, 0.98f);

        HowToPlayOverlay overlay = root.GetComponent<HowToPlayOverlay>();
        overlay.body = CreateText(panel.transform, "Body", new Vector2(0.5f, 0.58f), new Vector2(0f, 0f), 22f, TextAlignmentOptions.TopLeft);
        var bodyRt = overlay.body.rectTransform;
        bodyRt.anchorMin = new Vector2(0.06f, 0.28f);
        bodyRt.anchorMax = new Vector2(0.94f, 0.92f);
        bodyRt.offsetMin = Vector2.zero;
        bodyRt.offsetMax = Vector2.zero;
        // Page index sits above the footer so SKIP / GOT IT never covers "1 / 3".
        overlay.pageLabel = CreateText(panel.transform, "Page", new Vector2(0.5f, 0.14f), new Vector2(200f, 36f), 16f, TextAlignmentOptions.Center);

        TextMeshProUGUI backLabel = CreateButton(panel.transform, "Back", new Vector2(0.22f, 0.12f), "BACK", () => overlay.Back());
        overlay.backButton = backLabel != null ? backLabel.transform.parent.gameObject : null;
        overlay.nextLabel = CreateButton(panel.transform, "Next", new Vector2(0.78f, 0.12f), "NEXT", () => overlay.Next());
        // Full primer: GOT IT center. First-run SKIP sits top-right so it doesn't fight NEXT.
        overlay.closeLabel = CreateButton(panel.transform, "Close", new Vector2(0.5f, 0.12f), "GOT IT", () => overlay.CloseOrSkip());
        overlay.closeButton = overlay.closeLabel != null ? overlay.closeLabel.transform.parent.gameObject : null;
        WireHowToFocus(panel.transform);

        Instance = overlay;
        ChromeSafeAreaBootstrap.EnsureOn(root);
        root.SetActive(false);
        return overlay;
    }

    private static void WireHowToFocus(Transform panel)
    {
        Button back = panel.Find("Back")?.GetComponent<Button>();
        Button close = panel.Find("Close")?.GetComponent<Button>();
        Button next = panel.Find("Next")?.GetComponent<Button>();
        if (back == null || close == null || next == null) return;

        back.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = next, selectOnRight = close };
        close.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = back, selectOnRight = next };
        next.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = close, selectOnRight = back };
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

    private static TextMeshProUGUI CreateButton(Transform parent, string name, Vector2 anchor, string label, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.sizeDelta = new Vector2(150f, 48f);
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
        tmp.fontSize = 18f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    public void ShowFirstRun(System.Action closed = null)
    {
        firstRunMode = true;
        activePages = FirstRunPages;
        // Don't mark seen until finish/skip — mid-intro quit still reopens How-to.
        ShowInternal(markSeen: false, closed);
    }

    public void Show(bool markSeen = true, System.Action closed = null)
    {
        firstRunMode = false;
        activePages = FullPages;
        ShowInternal(markSeen, closed);
    }

    private void ShowInternal(bool markSeen, System.Action closed)
    {
        onClosed = closed;
        pageIndex = 0;
        Refresh();
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (markSeen && ProgressionManager.Instance != null)
            ProgressionManager.Instance.MarkTipSeen("howto_v1");
        AccessibilityRuntime.Ensure()?.ApplyAll();

        Transform next = transform.Find("Panel/Next");
        if (next != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(next.gameObject);
    }

    void Update()
    {
        if (!gameObject.activeInHierarchy) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        if (Gamepad.current != null)
        {
            if (Gamepad.current.bButton.wasPressedThisFrame)
            {
                Close();
                return;
            }
            if (Gamepad.current.rightShoulder.wasPressedThisFrame
                || Gamepad.current.dpad.right.wasPressedThisFrame)
                Next();
            else if (Gamepad.current.leftShoulder.wasPressedThisFrame
                     || Gamepad.current.dpad.left.wasPressedThisFrame)
                Back();
        }
    }

    public static bool ShouldAutoShow()
    {
        return ProgressionManager.Instance == null || !ProgressionManager.Instance.HasSeenTip("howto_v1");
    }

    private void Refresh()
    {
        pageIndex = Mathf.Clamp(pageIndex, 0, activePages.Length - 1);
        if (body != null) body.text = activePages[pageIndex];
        if (pageLabel != null) pageLabel.text = $"{pageIndex + 1} / {activePages.Length}";
        bool last = pageIndex >= activePages.Length - 1;
        bool first = pageIndex <= 0;
        if (nextLabel != null)
            nextLabel.text = firstRunMode && last ? "LET'S PLAY" : (last ? "DONE" : "NEXT");
        if (backButton != null)
            backButton.SetActive(!first);

        // First-run last page: widen + pulse LET'S PLAY as the hero CTA.
        if (firstRunMode && nextLabel != null)
        {
            RectTransform nextRt = nextLabel.transform.parent as RectTransform;
            if (nextRt != null)
            {
                nextRt.sizeDelta = last ? new Vector2(220f, 56f) : new Vector2(150f, 48f);
                UIButtonJuice juice = nextRt.GetComponent<UIButtonJuice>();
                if (last)
                {
                    if (juice == null) juice = nextRt.gameObject.AddComponent<UIButtonJuice>();
                    juice.pulseScaleAmount = 0.14f;
                    juice.pulseSpeed = 3.6f;
                    juice.SetPulse(true);
                }
                else if (juice != null)
                {
                    juice.SetPulse(false);
                }
            }
        }

        // First-run: SKIP INTRO on pages 1–2 only (top-right); last page is LET'S PLAY alone.
        if (closeButton != null)
            closeButton.SetActive(!firstRunMode || !last);
        if (closeLabel != null)
            closeLabel.text = firstRunMode ? "SKIP INTRO" : "GOT IT";
        if (closeButton != null)
        {
            RectTransform closeRt = closeButton.GetComponent<RectTransform>();
            if (closeRt != null)
            {
                if (firstRunMode)
                {
                    closeRt.anchorMin = closeRt.anchorMax = new Vector2(0.88f, 0.9f);
                    closeRt.sizeDelta = new Vector2(140f, 36f);
                    closeRt.anchoredPosition = Vector2.zero;
                    Image skipImg = closeButton.GetComponent<Image>();
                    if (skipImg != null)
                        skipImg.color = new Color(0.18f, 0.22f, 0.32f, 0.85f);
                    if (closeLabel != null) closeLabel.fontSize = 15f;
                }
                else
                {
                    closeRt.anchorMin = closeRt.anchorMax = new Vector2(0.5f, 0.12f);
                    closeRt.sizeDelta = new Vector2(150f, 48f);
                    closeRt.anchoredPosition = Vector2.zero;
                    Image gotImg = closeButton.GetComponent<Image>();
                    if (gotImg != null)
                        gotImg.color = new Color(0.25f, 0.45f, 0.75f, 1f);
                    if (closeLabel != null) closeLabel.fontSize = 20f;
                }
            }
        }
    }

    private void Next()
    {
        if (pageIndex >= activePages.Length - 1)
        {
            FinishFirstRunOrClose(diveIn: firstRunMode);
            return;
        }
        pageIndex++;
        Refresh();
    }

    private void Back()
    {
        pageIndex = Mathf.Max(0, pageIndex - 1);
        Refresh();
    }

    private void CloseOrSkip()
    {
        if (firstRunMode)
            FinishFirstRunOrClose(diveIn: true);
        else
            Close();
    }

    private void FinishFirstRunOrClose(bool diveIn)
    {
        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.MarkTipSeen("howto_v1");
        if (diveIn) onClosed = null;
        Close();
        if (diveIn)
        {
            MainMenuManager menu = Object.FindAnyObjectByType<MainMenuManager>();
            if (menu != null) menu.PlayCampaign();
        }
    }

    public void Close()
    {
        gameObject.SetActive(false);
        onClosed?.Invoke();
        onClosed = null;
    }
}
