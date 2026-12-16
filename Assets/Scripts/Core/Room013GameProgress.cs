using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class Room013GameProgress : MonoBehaviour
{
    const string SaveKey = "komnata013.save.v1";

    [Serializable]
    sealed class SaveData
    {
        public int version = 1;
        public List<string> discoveredClues = new List<string>();
    }

    public static Room013GameProgress Instance { get; private set; }
    SaveData data = new SaveData();
    public int DiscoveredCount => data.discoveredClues.Count;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }

    public bool HasDiscovered(string clueId)
    {
        return !string.IsNullOrWhiteSpace(clueId) && data.discoveredClues.Contains(clueId);
    }

    public bool RegisterClue(string clueId)
    {
        if (string.IsNullOrWhiteSpace(clueId) || HasDiscovered(clueId))
            return false;
        data.discoveredClues.Add(clueId);
        Save();
        return true;
    }

    public void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public void Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey))
        {
            data = new SaveData();
            return;
        }
        try
        {
            SaveData loaded = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
            data = loaded != null && loaded.version == 1 ? loaded : new SaveData();
            if (data.discoveredClues == null)
                data.discoveredClues = new List<string>();
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Room013: save data could not be read; starting a clean session. " + exception.Message);
            data = new SaveData();
        }
    }

    public void ResetProgress()
    {
        data = new SaveData();
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }
}
