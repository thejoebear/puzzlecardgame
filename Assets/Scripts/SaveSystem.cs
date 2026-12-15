using System.IO;
using UnityEngine;

public static class SaveSystem
{
    private static readonly string SavePath = Path.Combine(Application.persistentDataPath, "savegame.json");

    public static void Save(SaveData data)
    {
        if (data == null) return;
        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SavePath, json);
            ShipLog.Info($"<color=green>Game Saved to:</color> {SavePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveSystem] Failed to save: {e.Message}");
        }
    }

    public static SaveData Load()
    {
        if (!File.Exists(SavePath))
        {
            ShipLog.Info("No save file found, creating new SaveData.");
            return new SaveData();
        }

        try
        {
            string json = File.ReadAllText(SavePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data == null)
            {
                Debug.LogWarning("[SaveSystem] Save file parsed empty; starting fresh.");
                return new SaveData();
            }
            if (data.levelProgressList == null) data.levelProgressList = new System.Collections.Generic.List<LevelProgress>();
            if (data.discoveredFactIds == null) data.discoveredFactIds = new System.Collections.Generic.List<string>();
            return data;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveSystem] Corrupt save, starting fresh: {e.Message}");
            return new SaveData();
        }
    }

    public static void ClearSave()
    {
        try
        {
            if (File.Exists(SavePath))
                File.Delete(SavePath);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveSystem] Failed to clear save: {e.Message}");
        }

        // Atlas facts live in PlayerPrefs — wipe with the save blob
        if (CollectionManager.Instance != null)
            CollectionManager.Instance.ClearAllDiscoveries();
        else
        {
            PlayerPrefs.DeleteKey("DiscoveredFacts");
            PlayerPrefs.Save();
        }
    }
}
