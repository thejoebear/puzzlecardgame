using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Scales modal panels (victory / game-over) down slightly in landscape so CTAs stay on-screen.
/// </summary>
[ExecuteInEditMode]
public class LandscapePanelFit : MonoBehaviour
{
    public float landscapeScale = 0.88f;
    public float portraitScale = 1f;
    public float landscapeSpacing = 10f;
    public float portraitSpacing = 16f;

    private Vector2Int lastSize;
    private VerticalLayoutGroup vlg;
    private float cachedSpacing = -1f;

    void OnEnable()
    {
        vlg = GetComponent<VerticalLayoutGroup>();
        if (vlg != null && cachedSpacing < 0f) cachedSpacing = vlg.spacing;
        Apply();
    }

    void LateUpdate()
    {
        if (lastSize.x != Screen.width || lastSize.y != Screen.height)
            Apply();
    }

    private void Apply()
    {
        lastSize = new Vector2Int(Screen.width, Screen.height);
        bool landscape = Screen.width > Screen.height * 1.05f;
        transform.localScale = Vector3.one * (landscape ? landscapeScale : portraitScale);

        if (vlg == null) vlg = GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            if (cachedSpacing < 0f) cachedSpacing = vlg.spacing;
            vlg.spacing = landscape ? landscapeSpacing : Mathf.Max(cachedSpacing, portraitSpacing);
        }
    }

    public static void EnsureOn(GameObject panel)
    {
        if (panel == null) return;
        if (panel.GetComponent<LandscapePanelFit>() == null)
            panel.AddComponent<LandscapePanelFit>();
    }
}
