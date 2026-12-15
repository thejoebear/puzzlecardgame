using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Soft alpha pulse on the Daily button when a streak is at risk or Void day is open.
/// Attached at runtime by DailyMenuBinder — no prefab wiring.
/// </summary>
public class DailyStreakPulse : MonoBehaviour
{
    private CanvasGroup group;
    private bool pulsing;
    private bool hot;

    public static void SetActive(GameObject button, bool atRisk, bool hotPulse = false)
    {
        if (button == null) return;
        DailyStreakPulse pulse = button.GetComponent<DailyStreakPulse>();
        if (!atRisk)
        {
            if (pulse != null) pulse.StopPulse();
            return;
        }

        if (pulse == null) pulse = button.AddComponent<DailyStreakPulse>();
        pulse.StartPulse(hotPulse);
    }

    private void EnsureGroup()
    {
        if (group != null) return;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = true;
        group.interactable = true;
    }

    private void StartPulse(bool hotPulse)
    {
        EnsureGroup();
        hot = hotPulse;
        pulsing = true;
        enabled = true;
    }

    private void StopPulse()
    {
        pulsing = false;
        hot = false;
        if (group != null) group.alpha = 1f;
        transform.localScale = Vector3.one;
        enabled = false;
    }

    void Update()
    {
        if (!pulsing || group == null) return;
        // Gentle breathe — hotter near Triad/Week/Void-eve/Void day / final minutes.
        float speed = hot ? 3.1f : 2.2f;
        float floor = hot ? 0.58f : 0.72f;
        float peak = hot ? 1.045f : 1f;
        float t = (Mathf.Sin(Time.unscaledTime * speed) + 1f) * 0.5f;
        group.alpha = Mathf.Lerp(floor, 1f, t);
        if (hot)
        {
            float s = Mathf.Lerp(1f, peak, t);
            transform.localScale = new Vector3(s, s, 1f);
        }
        else if (transform.localScale.x != 1f)
        {
            transform.localScale = Vector3.one;
        }
    }
}
