using UnityEngine;
using TMPro;

/// <summary>
/// Project-wide display + body TMP font pair for celestial UI.
/// Place asset at Resources/UiTypography (or assign via Resources.Load).
/// </summary>
[CreateAssetMenu(fileName = "UiTypography", menuName = "Celestial/UI Typography", order = 10)]
public class UiTypography : ScriptableObject
{
    public TMP_FontAsset displayFont;
    public TMP_FontAsset bodyFont;

    private static UiTypography _cached;

    public static UiTypography Load()
    {
        if (_cached != null) return _cached;
        _cached = Resources.Load<UiTypography>("UiTypography");
        return _cached;
    }

    public static void ApplyRuntimeEverywhere()
    {
        var style = Load();
        if (style == null || (style.displayFont == null && style.bodyFont == null))
            return;

        var texts = UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var tmp in texts)
            ApplyTo(tmp, style);
    }

    public static void ApplyTo(TextMeshProUGUI tmp, UiTypography style = null)
    {
        if (tmp == null) return;
        style ??= Load();
        if (style == null) return;

        bool useDisplay = IsDisplayCandidate(tmp.gameObject.name, tmp.transform);
        TMP_FontAsset font = useDisplay ? style.displayFont : style.bodyFont;
        if (font == null) font = useDisplay ? style.bodyFont : style.displayFont;
        if (font == null) return;

        if (tmp.font != font)
            tmp.font = font;
    }

    public static bool IsDisplayCandidate(string objectName, Transform t = null)
    {
        string n = objectName ?? "";
        if (ContainsAny(n, "Title", "Header", "Rank", "Logo", "Brand", "Headline", "Display", "Continue"))
            return true;
        if (ContainsAny(n, "Fact", "Body", "Label", "Hint", "Tip", "Budget", "Desc", "Description", "Chip"))
            return false;

        // Parent name heuristics for generated UI
        if (t != null)
        {
            string p = t.parent != null ? t.parent.name : "";
            if (ContainsAny(p, "Title", "Header", "Rank"))
                return true;
        }

        // Larger titles tend to be display
        return false;
    }

    private static bool ContainsAny(string hay, params string[] needles)
    {
        for (int i = 0; i < needles.Length; i++)
        {
            if (hay.IndexOf(needles[i], System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }
}
