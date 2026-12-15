using UnityEngine;
using System;
using System.Collections.Generic;

public class CollectionManager : MonoBehaviour
{
    public static CollectionManager Instance;

    public static event Action<string, string> OnFactDiscovered; // stableId, displayText
    public static event Action<CardCategory, int> OnCategoryBatchDiscovered; // category, newCount

    private HashSet<string> discoveredKeys = new HashSet<string>();
    private HashSet<string> sessionNewKeys = new HashSet<string>();
    private readonly List<string> pendingRevealBuffer = new List<string>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadCollection();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public static string MakeKey(CardCategory category, int zeroBasedIndex)
    {
        return $"{category.ToString().ToLowerInvariant()}.{(zeroBasedIndex + 1):00}";
    }

    public bool DiscoverFact(string fact)
    {
        if (string.IsNullOrEmpty(fact)) return false;
        return DiscoverByKey(fact, fact);
    }

    public bool DiscoverFact(CardCategory category, int zeroBasedIndex, string displayText)
    {
        string key = MakeKey(category, zeroBasedIndex);
        string display = string.IsNullOrEmpty(displayText) ? key : displayText;
        return DiscoverByKey(key, display);
    }

    public bool DiscoverFact(CardData card)
    {
        if (card == null) return false;
        int index = Mathf.Max(0, card.rank - 1);
        return DiscoverFact(card.category, index, card.fact);
    }

    private bool DiscoverByKey(string key, string displayText)
    {
        if (string.IsNullOrEmpty(key)) return false;
        if (discoveredKeys.Contains(key)) return false;

        discoveredKeys.Add(key);
        sessionNewKeys.Add(key);
        pendingRevealBuffer.Add(displayText);
        SaveCollection();
        ShipLog.Info($"<color=green>New Fact Collected:</color> {displayText}");
        OnFactDiscovered?.Invoke(key, displayText);
        return true;
    }

    /// <summary>
    /// Discover every fact on a cleared foundation/tableau and toast the batch.
    /// </summary>
    public int DiscoverCardBatch(IEnumerable<CardData> cards, CardCategory? categoryHint = null)
    {
        if (cards == null) return 0;

        pendingRevealBuffer.Clear();
        int newlyFound = 0;
        CardCategory? cat = categoryHint;

        foreach (var card in cards)
        {
            if (card == null) continue;
            if (!cat.HasValue) cat = card.category;
            if (DiscoverFact(card)) newlyFound++;
        }

        if (newlyFound > 0 && cat.HasValue)
        {
            OnCategoryBatchDiscovered?.Invoke(cat.Value, newlyFound);
            bool constellationComplete = IsCategoryFullyRestored(cat.Value);
            ShowUnlockToast(cat.Value, newlyFound, constellationComplete);
        }

        return newlyFound;
    }

    private bool IsCategoryFullyRestored(CardCategory category)
    {
        FactPack pack = FindPack(category);
        if (pack == null) return false;
        return GetCollectedCount(pack) >= pack.FactCount && pack.FactCount > 0;
    }

    private static FactPack FindPack(CardCategory category)
    {
        if (EternalAtlasUI.Instance == null || EternalAtlasUI.Instance.allFactPacks == null)
            return null;
        foreach (var pack in EternalAtlasUI.Instance.allFactPacks)
        {
            if (pack != null && pack.category == category)
                return pack;
        }
        return null;
    }

    private void ShowUnlockToast(CardCategory category, int newCount, bool constellationComplete)
    {
        var toast = PlayFeedbackToast.Ensure();
        if (toast == null) return;

        if (constellationComplete)
        {
            toast.Show($"Constellation restored · {category} archive complete", 4.2f);
            return;
        }

        string sample = pendingRevealBuffer.Count > 0 ? PreferTitle(pendingRevealBuffer[0], 48) : category.ToString();
        if (newCount == 1)
            toast.Show($"Atlas leaf restored · {category}: {sample}", 3.6f);
        else
            toast.Show($"Atlas +{newCount} · {category} · {sample}", 3.8f);
    }

    private static string PreferTitle(string text, int max)
    {
        if (string.IsNullOrEmpty(text)) return text;
        int dash = text.IndexOf(" — ", System.StringComparison.Ordinal);
        if (dash > 0) text = text.Substring(0, dash).Trim();
        return Truncate(text, max);
    }

    private static string Truncate(string text, int max)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= max) return text;
        return text.Substring(0, max - 1).TrimEnd() + "…";
    }

    public bool IsFactDiscovered(string factOrKey)
    {
        if (string.IsNullOrEmpty(factOrKey)) return false;
        return discoveredKeys.Contains(factOrKey);
    }

    public bool IsFactDiscovered(CardCategory category, int zeroBasedIndex)
    {
        return discoveredKeys.Contains(MakeKey(category, zeroBasedIndex));
    }

    public bool IsFactDiscovered(FactPack pack, int zeroBasedIndex)
    {
        if (pack == null) return false;

        string stable = pack.GetStableId(zeroBasedIndex);
        if (discoveredKeys.Contains(stable)) return true;

        // Legacy saves stored the raw fact string.
        string body = pack.GetBody(zeroBasedIndex);
        if (!string.IsNullOrEmpty(body) && discoveredKeys.Contains(body)) return true;

        string cardText = pack.GetCardFactText(zeroBasedIndex);
        if (!string.IsNullOrEmpty(cardText) && discoveredKeys.Contains(cardText)) return true;

        return IsFactDiscovered(pack.category, zeroBasedIndex);
    }

    public bool WasDiscoveredThisSession(FactPack pack, int zeroBasedIndex)
    {
        if (pack == null) return false;
        string stable = pack.GetStableId(zeroBasedIndex);
        if (sessionNewKeys.Contains(stable)) return true;
        return sessionNewKeys.Contains(MakeKey(pack.category, zeroBasedIndex));
    }

    public void ClearSessionHighlights()
    {
        sessionNewKeys.Clear();
    }

    public int GetDiscoveredCount() => discoveredKeys.Count;

    public int GetSessionNewCount() => sessionNewKeys.Count;

    /// <summary>Best-effort atlas totals when EternalAtlasUI packs are wired.</summary>
    public void GetAtlasTotals(out int collected, out int total)
    {
        collected = 0;
        total = 0;
        if (EternalAtlasUI.Instance == null || EternalAtlasUI.Instance.allFactPacks == null)
        {
            collected = discoveredKeys.Count;
            return;
        }

        foreach (var pack in EternalAtlasUI.Instance.allFactPacks)
        {
            if (pack == null) continue;
            total += pack.FactCount;
            collected += GetCollectedCount(pack);
        }
    }

    public int GetCollectedCount(FactPack pack)
    {
        if (pack == null) return 0;
        int count = 0;
        int n = pack.FactCount;
        for (int i = 0; i < n; i++)
        {
            if (IsFactDiscovered(pack, i)) count++;
        }
        return count;
    }

    private void SaveCollection()
    {
        string data = string.Join("|", discoveredKeys);
        PlayerPrefs.SetString("DiscoveredFacts", data);
        PlayerPrefs.Save();
    }

    private void LoadCollection()
    {
        string data = PlayerPrefs.GetString("DiscoveredFacts", "");
        discoveredKeys = new HashSet<string>();
        if (string.IsNullOrEmpty(data)) return;

        string[] facts = data.Split('|');
        foreach (var f in facts)
        {
            if (!string.IsNullOrEmpty(f))
                discoveredKeys.Add(f);
        }
    }
}

// Extension method for older .NET compatibility if needed
public static class HashSetExtensions
{
    public static HashSet<T> ToHashSet<T>(this IEnumerable<T> source) => new HashSet<T>(source);
}
