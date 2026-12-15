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

    private HashSet<string> ToHashSet(IEnumerable<string> items) => new HashSet<string>(items);

    public void DiscoverFact(string fact)
    {
        if (string.IsNullOrEmpty(fact)) return;
        
        if (!discoveredFacts.Contains(fact))
        {
            discoveredFacts.Add(fact);
            SaveCollection();
            ShipLog.Info($"<color=green>New Fact Collected:</color> {fact}");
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
}

// Extension method for older .NET compatibility if needed
public static class HashSetExtensions
{
    public static HashSet<T> ToHashSet<T>(this IEnumerable<T> source) => new HashSet<T>(source);
}
