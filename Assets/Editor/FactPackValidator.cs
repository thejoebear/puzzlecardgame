#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// Menu tools to keep Eternal Atlas FactPacks at 13 unique titled leaves each.
/// </summary>
public static class FactPackValidator
{
    private const string FactPackFolder = "Assets/FactPacks";

    [MenuItem("Celestial/Atlas/Validate FactPacks")]
    public static void ValidateAll()
    {
        string[] guids = AssetDatabase.FindAssets("t:FactPack", new[] { FactPackFolder });
        var ids = new HashSet<string>();
        var report = new StringBuilder();
        int errors = 0;

        report.AppendLine($"Validating {guids.Length} FactPack assets…");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            FactPack pack = AssetDatabase.LoadAssetAtPath<FactPack>(path);
            if (pack == null)
            {
                report.AppendLine($"ERROR: could not load {path}");
                errors++;
                continue;
            }

            if (pack.FactCount != 13)
            {
                report.AppendLine($"ERROR: {pack.name} has {pack.FactCount} facts (expected 13)");
                errors++;
            }

            if (pack.entries == null || pack.entries.Count == 0)
            {
                report.AppendLine($"WARN: {pack.name} has no structured entries (legacy facts only)");
            }

            int n = pack.FactCount;
            for (int i = 0; i < n; i++)
            {
                string id = pack.GetStableId(i);
                string title = pack.GetTitle(i);
                string body = pack.GetBody(i);

                if (string.IsNullOrWhiteSpace(id))
                {
                    report.AppendLine($"ERROR: {pack.name}[{i}] missing id");
                    errors++;
                }
                else if (!ids.Add(id))
                {
                    report.AppendLine($"ERROR: duplicate id '{id}' in {pack.name}");
                    errors++;
                }

                if (string.IsNullOrWhiteSpace(title) || title.Length < 3)
                {
                    report.AppendLine($"ERROR: {pack.name}[{i}] weak title");
                    errors++;
                }

                if (string.IsNullOrWhiteSpace(body) || body.Length < 36)
                {
                    report.AppendLine($"ERROR: {pack.name}[{i}] body too short");
                    errors++;
                }
            }

            if (pack.entries != null && pack.facts != null && pack.entries.Count > 0 && pack.facts.Count != pack.entries.Count)
            {
                report.AppendLine($"WARN: {pack.name} legacy facts count ({pack.facts.Count}) != entries ({pack.entries.Count})");
            }
        }

        if (ids.Count > 0 && ids.Count != 117 && guids.Length == 9)
        {
            report.AppendLine($"WARN: expected 117 unique ids across 9 packs, found {ids.Count}");
        }

        if (errors == 0)
        {
            report.AppendLine($"OK — {ids.Count} unique leaves across {guids.Length} packs.");
            Debug.Log(report.ToString());
            EditorUtility.DisplayDialog("FactPack Validator", report.ToString(), "Nice");
        }
        else
        {
            report.AppendLine($"FAILED with {errors} error(s).");
            Debug.LogError(report.ToString());
            EditorUtility.DisplayDialog("FactPack Validator", report.ToString(), "Fix");
        }
    }

    [MenuItem("Celestial/Atlas/Sync Legacy Facts From Entries")]
    public static void SyncLegacyFacts()
    {
        string[] guids = AssetDatabase.FindAssets("t:FactPack", new[] { FactPackFolder });
        int synced = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            FactPack pack = AssetDatabase.LoadAssetAtPath<FactPack>(path);
            if (pack == null || pack.entries == null || pack.entries.Count == 0) continue;
            pack.SyncLegacyFactsFromEntries();
            EditorUtility.SetDirty(pack);
            synced++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Synced legacy facts on {synced} FactPack(s).");
    }
}
#endif
