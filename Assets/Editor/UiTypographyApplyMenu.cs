using System.IO;
using UnityEditor;
using UnityEngine;
using TMPro;

public static class UiTypographyApplyMenu
{
    private const string ResourcesAssetPath = "Assets/Resources/UiTypography.asset";
    private const string DisplayGuid = "8a89fa14b10d46a99122fd4f73fca9a2"; // Anton SDF
    private const string BodyGuid = "5302535af1044152a457ed104f1f4b91"; // Roboto-Bold SDF

    [MenuItem("Celestial/Apply UI Typography")]
    public static void ApplyUiTypography()
    {
        var style = EnsureTypographyAsset();
        if (style == null)
        {
            Debug.LogError("UiTypography asset could not be created.");
            return;
        }

        string[] folders = { "Assets/Prefabs/UI", "Assets/Prefabs" };
        string[] guids = AssetDatabase.FindAssets("t:Prefab", folders);
        int changed = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.Contains("/Prefabs/") && !path.Contains("\\Prefabs\\"))
                continue;
            if (path.Contains("CardPrefab") || path.Contains("/UI/") || path.Contains("\\UI\\"))
            {
                if (ApplyToPrefab(path, style))
                    changed++;
            }
        }

        // Explicit card prefab
        const string cardPath = "Assets/Prefabs/CardPrefab.prefab";
        if (File.Exists(cardPath) && ApplyToPrefab(cardPath, style))
            changed++;

        AssetDatabase.SaveAssets();
        Debug.Log($"Celestial UI Typography applied to {changed} prefab(s). Display={style.displayFont?.name}, Body={style.bodyFont?.name}");
    }

    [MenuItem("Celestial/Ensure UI Typography Asset")]
    public static void EnsureAssetMenu()
    {
        var style = EnsureTypographyAsset();
        if (style != null)
            Selection.activeObject = style;
    }

    private static UiTypography EnsureTypographyAsset()
    {
        var existing = AssetDatabase.LoadAssetAtPath<UiTypography>(ResourcesAssetPath);
        if (existing != null)
        {
            AssignFonts(existing);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        var style = ScriptableObject.CreateInstance<UiTypography>();
        AssignFonts(style);
        AssetDatabase.CreateAsset(style, ResourcesAssetPath);
        AssetDatabase.SaveAssets();
        return style;
    }

    private static void AssignFonts(UiTypography style)
    {
        if (style.displayFont == null)
        {
            string path = AssetDatabase.GUIDToAssetPath(DisplayGuid);
            style.displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }
        if (style.bodyFont == null)
        {
            string path = AssetDatabase.GUIDToAssetPath(BodyGuid);
            style.bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }
    }

    private static bool ApplyToPrefab(string path, UiTypography style)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        bool dirty = false;
        try
        {
            var tmps = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var tmp in tmps)
            {
                bool useDisplay = UiTypography.IsDisplayCandidate(tmp.gameObject.name, tmp.transform);
                // Card rank vs fact
                if (tmp.gameObject.name.IndexOf("Rank", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    useDisplay = true;
                if (tmp.gameObject.name.IndexOf("Fact", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    tmp.gameObject.name.IndexOf("Category", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    useDisplay = false;

                TMP_FontAsset font = useDisplay ? style.displayFont : style.bodyFont;
                if (font == null) continue;
                if (tmp.font == font) continue;

                // Skip TMP example highway sign by replacing; also replace LiberationSans
                tmp.font = font;
                dirty = true;
            }

            if (dirty)
                PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return dirty;
    }
}
