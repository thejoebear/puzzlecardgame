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
    private HashSet<string> seenHighlightKeys = new HashSet<string>();
    private readonly List<string> pendingRevealBuffer = new List<string>();
    private const string SeenPrefsKey = "AtlasSeenHighlights";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadCollection();
            LoadSeenHighlights();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // ProgressionManager may not exist during Awake — merge SaveData facts once ready
        MergeSaveDataFacts();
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
        FeelFeedback.Ensure()?.FactDiscovered(Vector3.zero);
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
            MaybeToastMilestone(cat.Value);
        }

        return newlyFound;
    }

    private void MaybeToastMilestone(CardCategory category)
    {
        FactPack pack = FindPack(category);
        if (pack == null || pack.FactCount <= 0) return;

        int collected = GetCollectedCount(pack);
        int total = pack.FactCount;
        // Constellation-complete toast already covers 100%.
        if (collected >= total) return;

        float pct = (float)collected / total;
        int announced = 0;
        foreach (int milestone in new[] { 25, 50, 75 })
        {
            if (pct < milestone / 100f) continue;
            string key = $"AtlasMilestone_{category}_{milestone}";
            if (PlayerPrefs.GetInt(key, 0) == 1) continue;
            PlayerPrefs.SetInt(key, 1);
            announced = milestone;
        }
        if (announced == 0) return;
        PlayerPrefs.Save();

        var toast = PlayFeedbackToast.Ensure();
        toast?.Show($"{category} archive {announced}% restored · {collected}/{total}", 3.2f);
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
            toast.Show($"✦ Constellation restored · {category} archive complete — open the Atlas", 4.2f);
            return;
        }

        string sample = pendingRevealBuffer.Count > 0 ? PreferTitle(pendingRevealBuffer[0], 48) : category.ToString();
        if (newCount == 1)
            toast.Show($"Atlas leaf · {category}: {sample}", 3.4f);
        else
            toast.Show($"Atlas +{newCount} leaves · {category} · {sample}", 3.6f);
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
        string fallback = MakeKey(pack.category, zeroBasedIndex);
        bool sessionNew = sessionNewKeys.Contains(stable) || sessionNewKeys.Contains(fallback);
        if (!sessionNew) return false;
        // Pulse only until the player has "seen" the leaf in the atlas.
        if (seenHighlightKeys.Contains(stable) || seenHighlightKeys.Contains(fallback))
            return false;
        return true;
    }

    public void MarkFactSeen(FactPack pack, int zeroBasedIndex)
    {
        if (pack == null) return;
        string stable = pack.GetStableId(zeroBasedIndex);
        if (seenHighlightKeys.Add(stable))
            SaveSeenHighlights();
    }

    public void MarkPackSeen(FactPack pack)
    {
        if (pack == null) return;
        bool dirty = false;
        for (int i = 0; i < pack.FactCount; i++)
        {
            if (!IsFactDiscovered(pack, i)) continue;
            string stable = pack.GetStableId(i);
            if (seenHighlightKeys.Add(stable)) dirty = true;
        }
        if (dirty) SaveSeenHighlights();
    }

    public void ClearSessionHighlights()
    {
        // Keep unread until MarkPackSeen; only clear the transient batch buffer.
        pendingRevealBuffer.Clear();
    }

    public int GetDiscoveredCount() => discoveredKeys.Count;

    public int GetSessionNewCount() => sessionNewKeys.Count;

    public int GetUnreadNewCount()
    {
        int unread = 0;
        foreach (var key in sessionNewKeys)
        {
            if (!seenHighlightKeys.Contains(key)) unread++;
        }
        return unread;
    }

    public int GetUnreadCount(FactPack pack)
    {
        if (pack == null) return 0;
        int unread = 0;
        for (int i = 0; i < pack.FactCount; i++)
        {
            if (WasDiscoveredThisSession(pack, i)) unread++;
        }
        return unread;
    }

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

    // Unit separator — fact bodies may contain '|' which previously corrupted the save blob
    private const char FactSeparator = '\u001f';

    private void SaveCollection()
    {
        string data = string.Join(FactSeparator.ToString(), discoveredKeys);
        PlayerPrefs.SetString("DiscoveredFacts", data);
        PlayerPrefs.Save();

        // Keep SaveData in sync so json backups / ClearSave paths stay consistent
        if (ProgressionManager.Instance != null)
        {
            var save = ProgressionManager.Instance.GetSaveData();
            if (save != null)
            {
                if (save.discoveredFactIds == null)
                    save.discoveredFactIds = new List<string>();
                save.discoveredFactIds.Clear();
                save.discoveredFactIds.AddRange(discoveredKeys);
                ProgressionManager.Instance.SaveProgress();
            }
        }
    }

    private void LoadCollection()
    {
        string data = PlayerPrefs.GetString("DiscoveredFacts", "");
        discoveredKeys = new HashSet<string>();
        if (string.IsNullOrEmpty(data)) return;

        // Prefer unit-separator format; fall back to legacy pipe-delimited saves
        char sep = data.IndexOf(FactSeparator) >= 0 ? FactSeparator : '|';
        foreach (var f in data.Split(sep))
        {
            if (!string.IsNullOrEmpty(f))
                discoveredKeys.Add(f);
        }
    }

    private void MergeSaveDataFacts()
    {
        if (ProgressionManager.Instance == null) return;
        var save = ProgressionManager.Instance.GetSaveData();
        if (save?.discoveredFactIds == null) return;

        bool added = false;
        foreach (var fact in save.discoveredFactIds)
        {
            if (string.IsNullOrEmpty(fact)) continue;
            if (discoveredKeys.Add(fact)) added = true;
        }
        if (added) SaveCollection();
    }

    /// <summary>Used by ClearSave so Atlas progress does not outlive the save blob.</summary>
    public void ClearAllDiscoveries()
    {
        discoveredKeys.Clear();
        sessionNewKeys.Clear();
        seenHighlightKeys.Clear();
        pendingRevealBuffer.Clear();
        PlayerPrefs.DeleteKey("DiscoveredFacts");
        PlayerPrefs.DeleteKey(SeenPrefsKey);
        PlayerPrefs.Save();
    }

    private void SaveSeenHighlights()
    {
        PlayerPrefs.SetString(SeenPrefsKey, string.Join("|", seenHighlightKeys));
        PlayerPrefs.Save();
    }

    private void LoadSeenHighlights()
    {
        seenHighlightKeys = new HashSet<string>();
        string data = PlayerPrefs.GetString(SeenPrefsKey, "");
        if (string.IsNullOrEmpty(data)) return;
        foreach (var key in data.Split('|'))
        {
            if (!string.IsNullOrEmpty(key))
                seenHighlightKeys.Add(key);
        }
    }
}

// Extension method for older .NET compatibility if needed
public static class HashSetExtensions
{
    public static HashSet<T> ToHashSet<T>(this IEnumerable<T> source) => new HashSet<T>(source);
}
