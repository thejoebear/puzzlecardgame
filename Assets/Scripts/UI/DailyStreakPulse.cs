using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Soft alpha pulse on the Daily button when a streak is at risk (uncleared today).
/// Attached at runtime by DailyMenuBinder — no prefab wiring.
/// </summary>
public class DailyStreakPulse : MonoBehaviour
{
    private CanvasGroup group;
    private bool pulsing;

    public static void SetActive(GameObject button, bool atRisk)
    {
        if (button == null) return;
        DailyStreakPulse pulse = button.GetComponent<DailyStreakPulse>();
        if (!atRisk)
        {
            if (pulse != null) pulse.StopPulse();
            return;
        }

        if (pulse == null) pulse = button.AddComponent<DailyStreakPulse>();
        pulse.StartPulse();
    }

    private void EnsureGroup()
    {
        if (group != null) return;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = true;
        group.interactable = true;
    }

    private void StartPulse()
    {
        EnsureGroup();
        pulsing = true;
        enabled = true;
    }

    private void StopPulse()
    {
        pulsing = false;
        if (group != null) group.alpha = 1f;
        enabled = false;
    }

    void Update()
    {
        if (!pulsing || group == null) return;
        // Gentle breathe — retention nudge, not alarm.
        float t = (Mathf.Sin(Time.unscaledTime * 2.2f) + 1f) * 0.5f;
        group.alpha = Mathf.Lerp(0.72f, 1f, t);
    }
}
