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

        bool isDaily = manager != null && manager.activeLevel != null && manager.activeLevel.isDailyChallenge;
        bool isVoid = manager != null && manager.activeLevel != null &&
            (manager.activeLevel.isTheVoid || manager.activeLevel.foundationSlots == 0);

        if (titleText != null)
        {
            if (isVoid) titleText.text = "VOID JAMMED";
            else if (isDaily) titleText.text = "ARCHIVE STALLED";
            else titleText.text = "NO MORE MOVES";
            LandscapePanelFit.EnsureOn(gameObject);
            StartCoroutine(PopTitle(titleText.transform));
        }

        if (subText == null) return;

        if (isVoid)
        {
            if (canUndo)
                subText.text = "Columns locked up. Undo, spend coins on Nebula or Astral Sight — Pull stays sealed in the Void.";
            else if (canAbility)
                subText.text = "No foundations here. Nebula reshuffles stacks; Astral Sight peels mystery — then Restart if needed.";
            else
                subText.text = "The Void ate your moves. Restart for a fresh solvable deal — streak waits for a clear.";
            return;
        }

        if (isDaily)
        {
            if (canUndo)
                subText.text = "Daily Archive stalled. Undo or spend coins on an ability — streak waits for a clear.";
            else if (canAbility)
                subText.text = "Spend Astral Coins on Sight, Pull, or Nebula — or Restart. First clear today keeps your streak.";
            else
                subText.text = "Out of moves on today's puzzle. Restart for a new deal — streak waits for a clear.";
            return;
        }

        if (canUndo)
            subText.text = "Try Undo to rewind, or spend Astral Coins on an ability — then Restart if needed.";
        else if (canAbility)
            subText.text = "Spend Astral Coins on Astral Sight, Gravitational Pull, or Nebula — or Restart for a fresh deal.";
        else
            subText.text = "Out of moves. Restart for a new solvable deal, or earn coins on wins to unlock abilities.";

        // Point at the best recovery: Undo → Abilities → Restart
        if (canUndo)
            HighlightRecoveryButton("UndoButton", 0.2f, 3.8f);
        else if (canAbility)
            PulseAbilityBar();
        HighlightRecoveryButton("RestartButton", canUndo ? 0.1f : 0.14f, canUndo ? 2.6f : 3.2f);
    }

    private static void PulseAbilityBar()
    {
        GameObject bar = GameObject.Find("AbilityBar");
        if (bar == null) return;
        foreach (var juice in bar.GetComponentsInChildren<UIButtonJuice>(true))
            juice.SetPulse(true);
        // Also pulse any bare Buttons that lack juice yet
        foreach (var btn in bar.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            if (!btn.interactable) continue;
            var juice = btn.GetComponent<UIButtonJuice>();
            if (juice == null) juice = btn.gameObject.AddComponent<UIButtonJuice>();
            juice.SetPulse(true);
        }
    }

    private static void HighlightRecoveryButton(string buttonName, float pulseAmount = 0.1f, float pulseSpeed = 2.8f)
    {
        if (string.IsNullOrEmpty(buttonName)) return;
        GameObject go = GameObject.Find(buttonName);
        if (go == null) return;
        var juice = go.GetComponent<UIButtonJuice>();
        if (juice == null) juice = go.AddComponent<UIButtonJuice>();
        juice.pulseScaleAmount = pulseAmount;
        juice.pulseSpeed = pulseSpeed;
        juice.SetPulse(true);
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
