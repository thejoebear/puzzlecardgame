using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// One-shot scene polish: SafeArea on key panels, settings binder, modifier HUD,
/// onboarding tips, reward toast, typography, and hint/undo budget label wiring.
/// </summary>
public class UiRuntimeBootstrap : MonoBehaviour
{
    private static readonly string[] SafeAreaTargets =
    {
        "SafeAreaContainer",
        "MainMenuPanel",
        "LevelSelectPanel",
        "VictoryPanel",
        "ShopPanel",
        "SettingsPanel",
        "GameOverPanel",
        "MenuPanel",
        "CreditsPanel"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var existing = UnityEngine.Object.FindAnyObjectByType<UiRuntimeBootstrap>();
        if (existing != null) return;
        var go = new GameObject("UiRuntimeBootstrap");
        go.AddComponent<UiRuntimeBootstrap>();
    }

    void Start()
    {
        EnsureSafeAreas();
        EnsureSafeOverlayRoot();
        EnsureSettingsBinder();
        EnsureModifierHud();
        EnsureOnboardingTips();
        EnsureRewardToast();
        WireHintUndoBudgetLabels();
        EnsureGameOverController();
        UiTypography.ApplyRuntimeEverywhere();
    }

    private static Transform GetOverlayParent()
    {
        GameObject safe = GameObject.Find("SafeAreaOverlays");
        if (safe != null) return safe.transform;

        GameObject container = GameObject.Find("SafeAreaContainer");
        if (container != null) return container.transform;

        Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        return canvas != null ? canvas.transform : null;
    }

    private static void EnsureSafeOverlayRoot()
    {
        if (GameObject.Find("SafeAreaOverlays") != null) return;
        Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject go = new GameObject("SafeAreaOverlays", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        if (go.GetComponent<SafeAreaController>() == null)
            go.AddComponent<SafeAreaController>();
    }

    private static void EnsureSafeAreas()
    {
        foreach (string name in SafeAreaTargets)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) continue;
            if (go.GetComponent<RectTransform>() == null) continue;
            if (go.GetComponent<SafeAreaController>() != null) continue;
            if (go.GetComponentInParent<SafeAreaController>() != null) continue;
            go.AddComponent<SafeAreaController>();
        }
    }

    private static void EnsureSettingsBinder()
    {
        GameObject settings = GameObject.Find("SettingsPanel");
        if (settings == null) return;
        if (settings.GetComponent<SettingsPanelBinder>() == null)
            settings.AddComponent<SettingsPanelBinder>();
    }

    private static void EnsureModifierHud()
    {
        if (UnityEngine.Object.FindAnyObjectByType<ModifierHud>() != null) return;
        Transform parent = GetOverlayParent();
        if (parent == null) return;

        GameObject go = new GameObject("ModifierHud", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -24f);
        rt.sizeDelta = new Vector2(960f, 88f);

        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(go.transform, false);
        var lrt = labelGo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(24f, 8f);
        lrt.offsetMax = new Vector2(-24f, -8f);

        var tmp = labelGo.AddComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Top;
        tmp.fontSize = 18f;
        tmp.color = new Color(0.92f, 0.95f, 1f, 0.98f);
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.text = "";

        var hud = go.AddComponent<ModifierHud>();
        hud.label = tmp;
        UiTypography.ApplyTo(tmp);
    }

    private static void EnsureOnboardingTips()
    {
        if (OnboardingTipSystem.Instance != null) return;
        if (UnityEngine.Object.FindAnyObjectByType<OnboardingTipSystem>() != null) return;

        Transform parent = GetOverlayParent();
        if (parent == null) return;

        GameObject root = new GameObject("OnboardingTipSystem", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        root.transform.SetParent(parent, false);
        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 28f);
        rt.sizeDelta = new Vector2(680f, 80f);
        root.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.16f, 0.9f);
        root.GetComponent<Image>().raycastTarget = false;

        GameObject textGo = new GameObject("TipText", typeof(RectTransform));
        textGo.transform.SetParent(root.transform, false);
        var trt = textGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(20f, 12f);
        trt.offsetMax = new Vector2(-20f, -12f);
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 24f;
        tmp.color = Color.white;

        var tips = root.AddComponent<OnboardingTipSystem>();
        tips.tipPanel = root;
        tips.tipText = tmp;
        UiTypography.ApplyTo(tmp);
        root.SetActive(false);
    }

    private static void EnsureRewardToast()
    {
        if (RewardToast.Instance != null) return;
        var go = new GameObject("RewardToast");
        go.AddComponent<RewardToast>();
    }

    private static void WireHintUndoBudgetLabels()
    {
        var manager = UnityEngine.Object.FindAnyObjectByType<SolitaireManager>();
        if (manager == null) return;

        if (manager.hintBudgetText == null)
        {
            var hintBtn = GameObject.Find("HintButton");
            if (hintBtn != null)
                manager.hintBudgetText = hintBtn.GetComponentInChildren<TextMeshProUGUI>(true);
        }
        if (manager.undoBudgetText == null)
        {
            var undoBtn = GameObject.Find("UndoButton");
            if (undoBtn != null)
                manager.undoBudgetText = undoBtn.GetComponentInChildren<TextMeshProUGUI>(true);
        }
        manager.RefreshHintUndoUI();
    }

    private static void EnsureGameOverController()
    {
        GameObject panel = GameObject.Find("GameOverPanel");
        if (panel == null) return;
        if (panel.GetComponent<GameOverPanelController>() == null)
            panel.AddComponent<GameOverPanelController>();
    }
}
