using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Keeps in-run chrome (ability bar, header action cluster) readable on landscape phones/iPads
/// without letting it swallow the tableau. Portrait keeps the taller band.
/// </summary>
[ExecuteInEditMode]
public class LandscapePlayChrome : MonoBehaviour
{
    [Header("Optional refs — auto-found if null")]
    public RectTransform abilityBar;
    public RectTransform headerBar;

    [Header("Landscape")]
    public float landscapeAbilityHeight = 52f;
    public float landscapeAbilityY = 14f;
    public float landscapeHeaderHeight = 58f;
    public float portraitAbilityHeight = 72f;
    public float portraitAbilityY = 20f;
    public float portraitHeaderHeight = 86f;
    public float landscapeMoveFont = 16f;
    public float portraitMoveFont = 21f;
    public float landscapeAbilityLabelFont = 15f;
    public float portraitAbilityLabelFont = 12f;
    public float landscapeAbilityCostFont = 18f;
    public float portraitAbilityCostFont = 16f;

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
                le.preferredHeight = landscape ? landscapeAbilityHeight + 8f : portraitAbilityHeight + 24f;

            // Readable ability cluster — still tighter than portrait, not crushed.
            HorizontalLayoutGroup hlg = abilityBar.GetComponent<HorizontalLayoutGroup>();
            if (hlg == null) hlg = abilityBar.GetComponentInChildren<HorizontalLayoutGroup>();
            if (hlg != null)
            {
                hlg.spacing = landscape ? 12f : 16f;
                hlg.padding.left = landscape ? 14 : 20;
                hlg.padding.right = landscape ? 14 : 20;
                hlg.padding.top = landscape ? 6 : 10;
                hlg.padding.bottom = landscape ? 6 : 10;
            }

            float btnH = landscape ? 44f : 60f;
            float btnW = landscape ? 140f : 160f;
            foreach (Transform child in abilityBar)
            {
                if (child == null || !child.name.EndsWith("Btn")) continue;
                LayoutElement btnLe = child.GetComponent<LayoutElement>();
                if (btnLe != null)
                {
                    btnLe.preferredHeight = btnH;
                    btnLe.preferredWidth = btnW;
                }
                RectTransform btnRt = child as RectTransform;
                if (btnRt != null)
                {
                    Vector2 size = btnRt.sizeDelta;
                    size.y = btnH;
                    size.x = btnW;
                    btnRt.sizeDelta = size;
                }

                foreach (var tmp in child.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (tmp == null) continue;
                    bool isCost = tmp.name == "Count" || tmp.name.IndexOf("Count", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    tmp.fontSize = isCost
                        ? (landscape ? landscapeAbilityCostFont : portraitAbilityCostFont)
                        : (landscape ? landscapeAbilityLabelFont : portraitAbilityLabelFont);
                    tmp.enableAutoSizing = false;
                }
            }
        }

        if (headerBar != null)
        {
            LayoutElement le = headerBar.GetComponent<LayoutElement>();
            if (le != null)
                le.preferredHeight = landscape ? landscapeHeaderHeight : portraitHeaderHeight;

            HorizontalLayoutGroup headerHlg = headerBar.GetComponent<HorizontalLayoutGroup>();
            if (headerHlg != null)
            {
                headerHlg.spacing = landscape ? 12f : 24f;
                headerHlg.padding.left = landscape ? 16 : 40;
                headerHlg.padding.right = landscape ? 16 : 40;
                headerHlg.padding.top = landscape ? 6 : 15;
                headerHlg.padding.bottom = landscape ? 6 : 15;
            }

            // Action cluster: Undo / Hint / stars / MENU — keep MENU clear of the star bar.
            Transform action = headerBar.Find("ActionGroup");
            if (action != null)
            {
                HorizontalLayoutGroup hlg = action.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null)
                {
                    hlg.spacing = landscape ? 14f : 20f;
                    hlg.padding.left = landscape ? 6 : 10;
                    hlg.padding.right = landscape ? 6 : 10;
                }

                LayoutElement actionLe = action.GetComponent<LayoutElement>();
                if (actionLe != null)
                    actionLe.preferredWidth = landscape ? 720f : 935f;

                Transform starBar = action.Find("StarProgressBar");
                if (starBar != null)
                {
                    LayoutElement starLe = starBar.GetComponent<LayoutElement>();
                    if (starLe != null)
                    {
                        starLe.preferredHeight = landscape ? 22f : 50f;
                        starLe.preferredWidth = landscape ? 280f : 450f;
                    }
                    RectTransform starRt = starBar as RectTransform;
                    if (starRt != null)
                    {
                        Vector2 size = starRt.sizeDelta;
                        size.y = landscape ? 22f : 40f;
                        size.x = landscape ? 280f : 400f;
                        starRt.sizeDelta = size;
                    }
                }

                Transform menu = action.Find("MenuButton");
                if (menu != null)
                {
                    LayoutElement menuLe = menu.GetComponent<LayoutElement>();
                    if (menuLe != null)
                    {
                        menuLe.preferredWidth = landscape ? 72f : 80f;
                        menuLe.preferredHeight = landscape ? 44f : 80f;
                        menuLe.minWidth = 64f;
                    }
                }
            }

            // Shrink the empty right Frame so it stops stealing width from Undo/Hint/MENU.
            Transform right = headerBar.Find("RightContainer");
            if (right != null)
            {
                LayoutElement rightLe = right.GetComponent<LayoutElement>();
                if (rightLe != null)
                {
                    rightLe.preferredWidth = landscape ? 120f : 180f;
                    rightLe.flexibleWidth = 0.35f;
                }
            }

            Transform levelBox = headerBar.Find("LevelNameContainer");
            if (levelBox != null)
            {
                LayoutElement levelLe = levelBox.GetComponent<LayoutElement>();
                if (levelLe != null)
                {
                    levelLe.preferredWidth = landscape ? 260f : 300f;
                    levelLe.preferredHeight = landscape ? 52f : 110f;
                }

                foreach (var tmp in levelBox.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (tmp == null) continue;
                    if (tmp.name == "LevelName")
                        tmp.fontSize = landscape ? 18f : 28f;
                    else if (tmp.name == "MoveCount")
                        tmp.fontSize = landscape ? landscapeMoveFont : portraitMoveFont;
                }
            }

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
                    ? Mathf.Min(Mathf.Max(cachedMoveFont, landscapeMoveFont), landscapeMoveFont + 2f)
                    : Mathf.Max(cachedMoveFont, portraitMoveFont);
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
