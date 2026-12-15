using UnityEngine;
using TMPro;
using System.Collections;

/// <summary>
/// Softens game-over with actionable guidance (undo / abilities / restart).
/// Hooks existing TitleText / Subtext children on GameOverPanel.
/// </summary>
public class GameOverPanelController : MonoBehaviour
{
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI subText;

    void Awake()
    {
        CacheTexts();
    }

    private void CacheTexts()
    {
        Transform title = transform.Find("TitleText");
        if (title != null) titleText = title.GetComponent<TextMeshProUGUI>();

        Transform sub = transform.Find("Subtext");
        if (sub != null) subText = sub.GetComponent<TextMeshProUGUI>();
    }

    public void ShowGuidance(SolitaireManager manager)
    {
        if (titleText == null || subText == null) CacheTexts();

        bool canUndo = manager != null && manager.solitaireHistory != null && manager.solitaireHistory.CanUndo;
        int coins = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
        bool canAbility = coins >= 5;

        if (titleText != null)
        {
            titleText.text = "NO MORE MOVES";
            LandscapePanelFit.EnsureOn(gameObject);
            StartCoroutine(PopTitle(titleText.transform));
        }

        if (subText == null) return;

        bool early = FirstSessionHook.Instance != null && FirstSessionHook.Instance.IsEarlySession();
        // First-loss panel copy (once) — warmer title; celebration panels stay on PR #9.
        if (FirstSessionHook.Instance != null
            && FirstSessionHook.Instance.TryGetFirstLossPanelCopy(out string lossTitle, out string lossSub, canUndo, canAbility))
        {
            if (titleText != null) titleText.text = lossTitle;
            subText.text = lossSub;
        }
        else if (canUndo)
            subText.text = early
                ? "No stress — Undo a few moves, or hit RETRY DEAL for a fresh solvable board."
                : "Try Undo to rewind, or spend Astral Coins on an ability — then Restart if needed.";
        else if (canAbility)
            subText.text = early
                ? "Spend coins on Sight / Pull / Nebula, or hit RETRY DEAL — every deal is solvable."
                : "Spend Astral Coins on Astral Sight, Gravitational Pull, or Nebula — or Restart for a fresh deal.";
        else
            subText.text = early
                ? "Hit RETRY DEAL for a new solvable board. Wins earn coins for abilities next time."
                : "Out of moves. Restart for a new solvable deal, or earn coins on wins to unlock abilities.";

        bool firstLoss = FirstSessionHook.Instance != null && FirstSessionHook.Instance.IsFirstLossPending();
        FirstSessionHook.Instance?.NotifyGameOver(manager);
        // After NotifyGameOver, TipFirstLoss is marked — use captured firstLoss for juice.

        if (firstLoss || early)
            RelabelRestartButton(early || firstLoss);

        // Point at the best recovery: Undo → Abilities → Restart
        // First loss: punchier Undo pulse so recovery reads immediately; time out so it doesn't stick.
        if (canUndo)
            StartCoroutine(HighlightRecoveryTimed(
                "UndoButton",
                firstLoss ? 0.28f : 0.2f,
                firstLoss ? 4.4f : 3.8f,
                firstLoss ? 4.8f : 3.6f));
        else if (canAbility)
            StartCoroutine(PulseAbilityBarTimed(firstLoss ? 4.6f : 3.8f));
        // First jam without Undo: punch RETRY DEAL harder so recovery is obvious.
        float restartPulse = firstLoss
            ? (canUndo ? 0.2f : 0.26f)
            : (canUndo ? 0.1f : 0.14f);
        float restartSpeed = firstLoss
            ? (canUndo ? 3.6f : 4.0f)
            : (canUndo ? 2.6f : 3.2f);
        StartCoroutine(HighlightRecoveryTimed(
            "RestartButton",
            restartPulse,
            restartSpeed,
            firstLoss ? 5.0f : 3.8f));
    }

    private static void RelabelRestartButton(bool earlySession)
    {
        GameObject go = GameObject.Find("RestartButton");
        if (go == null) return;
        TextMeshProUGUI label = go.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label == null) return;
        label.text = earlySession ? "RETRY DEAL" : "RESTART";
    }

    private IEnumerator PulseAbilityBarTimed(float seconds)
    {
        GameObject bar = GameObject.Find("AbilityBar");
        if (bar == null) yield break;
        var juices = new System.Collections.Generic.List<UIButtonJuice>();
        foreach (var juice in bar.GetComponentsInChildren<UIButtonJuice>(true))
        {
            juice.SetPulse(true);
            juices.Add(juice);
        }
        // Also pulse any bare Buttons that lack juice yet
        foreach (var btn in bar.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            if (!btn.interactable) continue;
            var juice = btn.GetComponent<UIButtonJuice>();
            if (juice == null) juice = btn.gameObject.AddComponent<UIButtonJuice>();
            juice.SetPulse(true);
            if (!juices.Contains(juice)) juices.Add(juice);
        }
        yield return new WaitForSecondsRealtime(seconds);
        foreach (var juice in juices)
        {
            if (juice != null) juice.SetPulse(false);
        }
    }

    private IEnumerator HighlightRecoveryTimed(string buttonName, float pulseAmount, float pulseSpeed, float seconds)
    {
        if (string.IsNullOrEmpty(buttonName)) yield break;
        GameObject go = GameObject.Find(buttonName);
        if (go == null) yield break;
        var juice = go.GetComponent<UIButtonJuice>();
        if (juice == null) juice = go.AddComponent<UIButtonJuice>();
        juice.pulseScaleAmount = pulseAmount;
        juice.pulseSpeed = pulseSpeed;
        juice.SetPulse(true);
        yield return new WaitForSecondsRealtime(seconds);
        if (juice != null) juice.SetPulse(false);
    }

    private IEnumerator PopTitle(Transform title)
    {
        if (title == null) yield break;
        Vector3 baseScale = Vector3.one;
        title.localScale = baseScale * 0.64f;
        float elapsed = 0f;
        while (elapsed < 0.28f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.28f);
            float s = Mathf.Lerp(0.64f, 1.16f, t);
            if (t > 0.7f) s = Mathf.Lerp(1.16f, 1f, (t - 0.7f) / 0.3f);
            title.localScale = baseScale * s;
            yield return null;
        }
        title.localScale = baseScale;
    }

    public static void AttachAndShow(GameObject panel, SolitaireManager manager)
    {
        if (panel == null) return;
        LandscapePanelFit.EnsureOn(panel);
        GameOverPanelController ctrl = panel.GetComponent<GameOverPanelController>();
        if (ctrl == null) ctrl = panel.AddComponent<GameOverPanelController>();
        ctrl.ShowGuidance(manager);
    }
}
