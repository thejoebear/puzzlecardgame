using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class FactEntry
{
    [Tooltip("Short line shown on the playing card (~40 chars).")]
    [TextArea(1, 2)]
    public string cardText;

    [Tooltip("Full line shown in the Eternal Atlas / collection.")]
    [TextArea(2, 4)]
    public string atlasText;

    public string CardText
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(cardText)) return cardText.Trim();
            return FactPack.MakeCardText(atlasText);
        }
    }

    public string AtlasText
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(atlasText)) return atlasText.Trim();
            return (cardText ?? "").Trim();
        }
    }
}

[CreateAssetMenu(fileName = "NewFactPack", menuName = "Solitaire/FactPack")]
public class FactPack : ScriptableObject
{
    public CardCategory category;

    [Tooltip("Preferred dual-length fact list.")]
    public List<FactEntry> entries = new List<FactEntry>();

    [Tooltip("Legacy single-string list. Migrated into entries at runtime if entries is empty.")]
    [TextArea(2, 5)]
    public List<string> facts = new List<string>();

    public int Count
    {
        get
        {
            EnsureMigrated();
            return entries != null ? entries.Count : 0;
        }
    }

    /// <summary>Zero-based index, wraps forever so ranks beyond pack size never placeholder.</summary>
    public FactEntry GetEntry(int zeroBasedIndex)
    {
        EnsureMigrated();
        if (entries == null || entries.Count == 0) return null;
        int i = ((zeroBasedIndex % entries.Count) + entries.Count) % entries.Count;
        return entries[i];
    }

    public string GetCardFact(int zeroBasedIndex)
    {
        var e = GetEntry(zeroBasedIndex);
        return e != null ? e.CardText : "";
    }

    public string GetAtlasFact(int zeroBasedIndex)
    {
        var e = GetEntry(zeroBasedIndex);
        return e != null ? e.AtlasText : "";
    }

    /// <summary>Atlas strings for collection UI (never returns null entries).</summary>
    public IEnumerable<string> EnumerateAtlasFacts()
    {
        EnsureMigrated();
        if (entries == null) yield break;
        for (int i = 0; i < entries.Count; i++)
        {
            string atlas = entries[i] != null ? entries[i].AtlasText : "";
            if (!string.IsNullOrEmpty(atlas))
                yield return atlas;
        }
    }

    private void OnEnable() => EnsureMigrated();

    private void EnsureMigrated()
    {
        if (entries == null) entries = new List<FactEntry>();
        if (entries.Count > 0) return;
        if (facts == null || facts.Count == 0) return;

        for (int i = 0; i < facts.Count; i++)
        {
            string atlas = facts[i];
            if (string.IsNullOrWhiteSpace(atlas)) continue;
            entries.Add(new FactEntry
            {
                atlasText = atlas.Trim(),
                cardText = MakeCardText(atlas)
            });
        }
    }

    public static string MakeCardText(string atlas, int maxChars = 42)
    {
        if (string.IsNullOrWhiteSpace(atlas)) return "";
        string t = atlas.Trim();
        if (t.Length <= maxChars) return t;

        int cut = maxChars - 1;
        int space = t.LastIndexOf(' ', cut);
        if (space >= maxChars / 2) cut = space;
        return t.Substring(0, cut).TrimEnd(',', '.', ';', ':') + "…";
    }

    public static FactPack FindForCategory(CardCategory category)
    {
        var packs = Resources.FindObjectsOfTypeAll<FactPack>();
        FactPack best = null;
        for (int i = 0; i < packs.Length; i++)
        {
            var p = packs[i];
            if (p == null || p.category != category) continue;
            // Prefer packs that live as assets (not runtime clones).
            if (!string.IsNullOrEmpty(p.name))
                best = p;
        }
        return best;
    }
}
