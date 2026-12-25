using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    public static Inventory Instance { get; private set; }

    private readonly Dictionary<string, int> items = new Dictionary<string, int>();
    private string savePath;

    [System.Serializable]
    private class ItemEntry
    {
        public string name;
        public int amount;
    }

    [System.Serializable]
    private class SaveData
    {
        public List<ItemEntry> items = new List<ItemEntry>();
    }

    void Awake()
    {
        // Only one inventory exists. A copy from a newly loaded scene removes itself.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Save file lives in the player's own data folder
        savePath = Path.Combine(Application.persistentDataPath, "inventory.json");
        Load();
    }

    public void Add(string itemName, int amount)
    {
        if (!items.ContainsKey(itemName))
            items[itemName] = 0;

        items[itemName] += amount;
        Debug.Log("Added " + itemName + " x" + amount + " (total " + items[itemName] + ")");

        Save();
    }

    public int Get(string itemName)
    {
        return items.TryGetValue(itemName, out int amount) ? amount : 0;
    }

    // Read-only copy of everything in the inventory, for the inventory screen later
    public List<KeyValuePair<string, int>> GetAll()
    {
        return new List<KeyValuePair<string, int>>(items);
    }

    void Save()
    {
        SaveData data = new SaveData();
        foreach (KeyValuePair<string, int> pair in items)
            data.items.Add(new ItemEntry { name = pair.Key, amount = pair.Value });

        File.WriteAllText(savePath, JsonUtility.ToJson(data, true));
    }

    void Load()
    {
        if (!File.Exists(savePath))
        {
            Debug.Log("No inventory save found. Starting empty.");
            return;
        }

        SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
        items.Clear();

        foreach (ItemEntry entry in data.items)
            items[entry.name] = entry.amount;

        Debug.Log("Inventory loaded from " + savePath);
    }

    // Shows the save location in the Console, so you can find the file
    [ContextMenu("Log save path")]
    void LogSavePath()
    {
        Debug.Log(Path.Combine(Application.persistentDataPath, "inventory.json"));
    }

    // Deletes the save file, for testing a fresh start
    [ContextMenu("Delete save")]
    void DeleteSave()
    {
        if (File.Exists(savePath))
            File.Delete(savePath);
        items.Clear();
        Debug.Log("Inventory save deleted.");
    }
}