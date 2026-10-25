using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// CanvasGroup fade + slight scale for panel show/hide. Uses unscaled time so pause menus animate.
/// </summary>
public static class UIPanelTransition
{
    public const float Duration = 0.18f;
    private const float FromScale = 0.98f;

    private static readonly Dictionary<int, Coroutine> Active = new Dictionary<int, Coroutine>();
    private static MonoBehaviour Runner;

    public static void Show(GameObject panel)
    {
        if (panel == null) return;
        EnsureRunner();
        Cancel(panel);
        panel.SetActive(true);
        var cg = GetOrAddGroup(panel);
        cg.interactable = true;
        cg.blocksRaycasts = true;
        Active[panel.GetInstanceID()] = Runner.StartCoroutine(FadeRoutine(panel, cg, 0f, 1f, FromScale, 1f, deactivateAtEnd: false));
    }

    public static void Hide(GameObject panel)
    {
        if (panel == null) return;
        if (!panel.activeInHierarchy)
        {
            panel.SetActive(false);
            return;
        }
        EnsureRunner();
        Cancel(panel);
        var cg = GetOrAddGroup(panel);
        cg.interactable = false;
        cg.blocksRaycasts = false;
        Active[panel.GetInstanceID()] = Runner.StartCoroutine(FadeRoutine(panel, cg, cg.alpha, 0f, panel.transform.localScale.x, FromScale, deactivateAtEnd: true));
    }

    /// <summary>Immediate hide, cancelling any in-flight fade (e.g. starting a level).</summary>
    public static void HideImmediate(GameObject panel)
    {
        if (panel == null) return;
        Cancel(panel);
        var cg = panel.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
        }
        panel.transform.localScale = Vector3.one;
        panel.SetActive(false);
    }

    public static void Cancel(GameObject panel)
    {
        if (panel == null || Runner == null) return;
        int id = panel.GetInstanceID();
        if (Active.TryGetValue(id, out Coroutine co) && co != null)
        {
            Runner.StopCoroutine(co);
            Active.Remove(id);
        }
    }

    private static void EnsureRunner()
    {
        if (Runner != null) return;
        var go = new GameObject("UIPanelTransitionRunner");
        Object.DontDestroyOnLoad(go);
        Runner = go.AddComponent<UIPanelTransitionHost>();
    }

    private static CanvasGroup GetOrAddGroup(GameObject panel)
    {
        var cg = panel.GetComponent<CanvasGroup>();
        if (cg == null) cg = panel.AddComponent<CanvasGroup>();
        return cg;
    }

    private static IEnumerator FadeRoutine(GameObject panel, CanvasGroup cg, float fromA, float toA, float fromS, float toS, bool deactivateAtEnd)
    {
        float t = 0f;
        Transform tr = panel.transform;
        while (t < Duration)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / Duration);
            float e = u * u * (3f - 2f * u);
            cg.alpha = Mathf.Lerp(fromA, toA, e);
            float s = Mathf.Lerp(fromS, toS, e);
            tr.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        cg.alpha = toA;
        tr.localScale = new Vector3(toS, toS, 1f);
        Active.Remove(panel.GetInstanceID());

        if (deactivateAtEnd)
        {
            panel.SetActive(false);
            cg.alpha = 1f;
            tr.localScale = Vector3.one;
            cg.interactable = true;
            cg.blocksRaycasts = true;
        }
    }

    private sealed class UIPanelTransitionHost : MonoBehaviour { }
}
