using UnityEngine;
using System.Collections.Generic;

public class CollectionManager : MonoBehaviour
{
    public static CollectionManager Instance;

    private HashSet<string> discoveredFacts = new List<string>().ToHashSet();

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

    void Start()
    {
        // ProgressionManager may not exist during Awake — merge SaveData facts once ready
        MergeSaveDataFacts();
    }

    private HashSet<string> ToHashSet(IEnumerable<string> items) => new HashSet<string>(items);

    public void DiscoverFact(string fact)
    {
        if (string.IsNullOrEmpty(fact)) return;
        
        if (!discoveredFacts.Contains(fact))
        {
            discoveredFacts.Add(fact);
            SaveCollection();
            Debug.Log($"<color=green>New Fact Collected:</color> {fact}");
            FeelFeedback.Ensure()?.FactDiscovered(Vector3.zero);
        }
    }

    public bool IsFactDiscovered(string fact) => discoveredFacts.Contains(fact);

    public int GetDiscoveredCount() => discoveredFacts.Count;

    // Unit separator — facts may contain '|' which previously corrupted the save blob
    private const char FactSeparator = '\u001f';

    private void SaveCollection()
    {
        string data = string.Join(FactSeparator.ToString(), discoveredFacts);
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
                save.discoveredFactIds.AddRange(discoveredFacts);
                ProgressionManager.Instance.SaveProgress();
            }
        }
    }

    private void LoadCollection()
    {
        string data = PlayerPrefs.GetString("DiscoveredFacts", "");
        if (string.IsNullOrEmpty(data)) return;

        // Prefer unit-separator format; fall back to legacy pipe-delimited saves
        char sep = data.IndexOf(FactSeparator) >= 0 ? FactSeparator : '|';
        string[] facts = data.Split(sep);
        discoveredFacts = new HashSet<string>(facts);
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
            if (discoveredFacts.Add(fact)) added = true;
        }
        if (added) SaveCollection();
    }

    /// <summary>Used by ClearSave so Atlas progress does not outlive the save blob.</summary>
    public void ClearAllDiscoveries()
    {
        discoveredFacts.Clear();
        PlayerPrefs.DeleteKey("DiscoveredFacts");
        PlayerPrefs.Save();
    }
}

// Extension method for older .NET compatibility if needed
public static class HashSetExtensions
{
    public static HashSet<T> ToHashSet<T>(this IEnumerable<T> source) => new HashSet<T>(source);
}
