using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class AtlasFact
{
    [Tooltip("Stable id used for save progress, e.g. science.03")]
    public string id;

    [Tooltip("Short archive headline shown in the Atlas list")]
    public string title;

    [TextArea(2, 5)]
    [Tooltip("Full trivia body")]
    public string body;
}

[CreateAssetMenu(fileName = "NewFactPack", menuName = "Solitaire/FactPack")]
public class FactPack : ScriptableObject
{
    public CardCategory category;

    [Tooltip("Structured atlas entries (preferred).")]
    public List<AtlasFact> entries = new List<AtlasFact>();

    [Tooltip("Legacy flat facts. Used when entries is empty, and kept in sync for older callers.")]
    [TextArea(2, 5)]
    public List<string> facts = new List<string>();

    public int FactCount
    {
        get
        {
            if (entries != null && entries.Count > 0) return entries.Count;
            return facts != null ? facts.Count : 0;
        }
    }

    public AtlasFact GetEntry(int index)
    {
        if (entries != null && index >= 0 && index < entries.Count)
            return entries[index];
        return null;
    }

    public string GetStableId(int index)
    {
        AtlasFact entry = GetEntry(index);
        if (entry != null && !string.IsNullOrEmpty(entry.id))
            return entry.id;

        string slug = category.ToString().ToLowerInvariant();
        return $"{slug}.{(index + 1):00}";
    }

    public string GetTitle(int index)
    {
        AtlasFact entry = GetEntry(index);
        if (entry != null && !string.IsNullOrEmpty(entry.title))
            return entry.title;

        string body = GetBody(index);
        if (string.IsNullOrEmpty(body)) return $"Archive {(index + 1):00}";

        int cut = body.IndexOf('.');
        if (cut > 8 && cut < 48) return body.Substring(0, cut).Trim();
        if (body.Length <= 42) return body;
        return body.Substring(0, 39).TrimEnd() + "…";
    }

    public string GetBody(int index)
    {
        AtlasFact entry = GetEntry(index);
        if (entry != null && !string.IsNullOrEmpty(entry.body))
            return entry.body;

        if (facts != null && index >= 0 && index < facts.Count)
            return facts[index];

        return $"{category} Fact #{index + 1}";
    }

    /// <summary>Text stamped onto a card for discovery / legacy saves.</summary>
    public string GetCardFactText(int index)
    {
        AtlasFact entry = GetEntry(index);
        if (entry != null)
        {
            if (!string.IsNullOrEmpty(entry.title) && !string.IsNullOrEmpty(entry.body))
                return $"{entry.title} — {entry.body}";
            if (!string.IsNullOrEmpty(entry.body))
                return entry.body;
            if (!string.IsNullOrEmpty(entry.title))
                return entry.title;
        }

        return GetBody(index);
    }

#if UNITY_EDITOR
    /// <summary>Keeps the legacy facts list mirrored for Inspector/debug callers.</summary>
    public void SyncLegacyFactsFromEntries()
    {
        if (entries == null || entries.Count == 0) return;
        facts = new List<string>(entries.Count);
        foreach (var e in entries)
            facts.Add(string.IsNullOrEmpty(e.body) ? (e.title ?? string.Empty) : e.body);
    }

    private void OnValidate()
    {
        if (entries == null) return;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] == null) continue;
            if (string.IsNullOrWhiteSpace(entries[i].id))
                entries[i].id = $"{category.ToString().ToLowerInvariant()}.{(i + 1):00}";
        }

        if (entries.Count > 0 && (facts == null || facts.Count != entries.Count))
            SyncLegacyFactsFromEntries();
    }
#endif
}
