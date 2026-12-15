using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Keeps in-run chrome (ability bar, header action cluster) from eating tableau height on landscape phones/iPads.
/// </summary>
[ExecuteInEditMode]
public class LandscapePlayChrome : MonoBehaviour
{
    [Header("Optional refs — auto-found if null")]
    public RectTransform abilityBar;
    public RectTransform headerBar;

    [Header("Landscape")]
    public float landscapeAbilityHeight = 52f;
    public float landscapeAbilityY = 10f;
    public float landscapeHeaderHeight = 72f;
    public float portraitAbilityHeight = 60f;
    public float portraitAbilityY = 20f;
    public float portraitHeaderHeight = 90f;

    private Vector2Int lastSize;
    private bool wired;

    void OnEnable()
    {
        ResolveRefs();
        Apply(force: true);
    }

    void LateUpdate()
    {
        if (!wired) ResolveRefs();
        if (lastSize.x != Screen.width || lastSize.y != Screen.height)
            Apply(force: false);
    }

    private void ResolveRefs()
    {
        if (abilityBar == null)
        {
            var go = GameObject.Find("AbilityBar");
            if (go != null) abilityBar = go.GetComponent<RectTransform>();
        }
        if (headerBar == null)
        {
            var go = GameObject.Find("HeaderBar");
            if (go != null) headerBar = go.GetComponent<RectTransform>();
        }
        wired = abilityBar != null || headerBar != null;
    }

    private void Apply(bool force)
    {
        lastSize = new Vector2Int(Screen.width, Screen.height);
        bool landscape = Screen.width > Screen.height * 1.05f;

        if (abilityBar != null)
        {
            abilityBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                landscape ? landscapeAbilityHeight : portraitAbilityHeight);
            Vector2 pos = abilityBar.anchoredPosition;
            pos.y = landscape ? landscapeAbilityY : portraitAbilityY;
            abilityBar.anchoredPosition = pos;

            LayoutElement le = abilityBar.GetComponent<LayoutElement>();
            if (le != null)
                le.preferredHeight = landscape ? landscapeAbilityHeight + 20f : portraitAbilityHeight + 40f;

            // Slightly tighter ability button cluster in landscape
            HorizontalLayoutGroup hlg = abilityBar.GetComponent<HorizontalLayoutGroup>();
            if (hlg == null) hlg = abilityBar.GetComponentInChildren<HorizontalLayoutGroup>();
            if (hlg != null) hlg.spacing = landscape ? 10f : 18f;
        }

        if (headerBar != null)
        {
            LayoutElement le = headerBar.GetComponent<LayoutElement>();
            if (le != null)
                le.preferredHeight = landscape ? landscapeHeaderHeight : portraitHeaderHeight;

            // Tighten action button cluster spacing in landscape
            Transform action = headerBar.Find("ActionGroup");
            if (action != null)
            {
                HorizontalLayoutGroup hlg = action.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null) hlg.spacing = landscape ? 12f : 25f;
            }
        }
    }

    /// <summary>Attach under the board root so chrome follows orientation without scene wiring.</summary>
    public static void EnsureOn(GameObject host)
    {
        if (host == null) return;
        if (host.GetComponent<LandscapePlayChrome>() == null)
            host.AddComponent<LandscapePlayChrome>();
    }
}
