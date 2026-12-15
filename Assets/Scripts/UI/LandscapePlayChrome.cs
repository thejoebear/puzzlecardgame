using UnityEngine;
using UnityEngine.UI;
using TMPro;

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
    public float landscapeMoveFont = 18f;
    public float portraitMoveFont = 22f;

    private Vector2Int lastSize;
    private bool wired;
    private TextMeshProUGUI moveCountLabel;
    private float cachedMoveFont = -1f;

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

            float btnScale = landscape ? 0.9f : 1f;
            for (int i = 0; i < abilityBar.childCount; i++)
            {
                Transform child = abilityBar.GetChild(i);
                if (child.GetComponent<UnityEngine.UI.Button>() == null
                    && child.GetComponentInChildren<UnityEngine.UI.Button>() == null)
                    continue;
                child.localScale = Vector3.one * btnScale;
            }
        }

        if (headerBar != null)
        {
            LayoutElement le = headerBar.GetComponent<LayoutElement>();
            if (le != null)
                le.preferredHeight = landscape ? landscapeHeaderHeight : portraitHeaderHeight;

            // Tighten action button cluster spacing / size in landscape
            Transform action = headerBar.Find("ActionGroup");
            if (action != null)
            {
                HorizontalLayoutGroup hlg = action.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null) hlg.spacing = landscape ? 12f : 25f;
                action.localScale = Vector3.one * (landscape ? 0.88f : 1f);
            }

            // Shrink move-count type so the header band can stay shorter
            if (moveCountLabel == null)
            {
                Transform move = headerBar.Find("MoveCount")
                    ?? FindDeepChild(headerBar, "MoveCount");
                if (move != null) moveCountLabel = move.GetComponent<TextMeshProUGUI>();
            }
            if (moveCountLabel != null)
            {
                if (cachedMoveFont < 0f) cachedMoveFont = moveCountLabel.fontSize;
                moveCountLabel.fontSize = landscape
                    ? Mathf.Min(cachedMoveFont, landscapeMoveFont)
                    : Mathf.Max(cachedMoveFont, portraitMoveFont);
            }

            Transform starBar = headerBar.Find("StarProgressBar");
            if (starBar != null)
            {
                LayoutElement starLe = starBar.GetComponent<LayoutElement>();
                if (starLe != null && starLe.preferredHeight > 0f)
                    starLe.preferredHeight = landscape ? 28f : 36f;
                RectTransform starRt = starBar as RectTransform;
                if (starRt != null)
                {
                    Vector2 size = starRt.sizeDelta;
                    size.y = landscape ? 28f : 40f;
                    starRt.sizeDelta = size;
                }
            }
        }
    }

    private static Transform FindDeepChild(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeepChild(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    /// <summary>Attach under the board root so chrome follows orientation without scene wiring.</summary>
    public static void EnsureOn(GameObject host)
    {
        if (host == null) return;
        if (host.GetComponent<LandscapePlayChrome>() == null)
            host.AddComponent<LandscapePlayChrome>();
    }
}
