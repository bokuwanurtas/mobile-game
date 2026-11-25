using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    private static SaveManager _instance;

    public static SaveManager instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("SaveManager");
                _instance = go.AddComponent<SaveManager>();
            }
            return _instance;
        }
    }

    public SaveData data;
    public int runScore = 0; 

    private string filePath;

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        filePath = Path.Combine(Application.persistentDataPath, "save.json");
        Load();
    }


    public void Load()
    {
        if (File.Exists(filePath) == false)
        {
            data = CreateDefaultData();
            return;
        }

        try
        {
            string json = File.ReadAllText(filePath);
            data = JsonUtility.FromJson<SaveData>(json);

            if (data != null && !json.Contains("\"sfxVol\""))
            {
                data.sfxVol = 0.8f;
            }

            if (data == null)
            {
                data = CreateDefaultData();
            }

            if (data.unlocked == null)
            {
                data.unlocked = new List<int>();
            }

            if (data.unlocked.Contains(1) == false)
            {
                data.unlocked.Add(1);
            }

            if (data.musicVol < 0f || data.musicVol > 1f)
            {
                data.musicVol = 0.8f;
            }
            if (data.sfxVol < 0f || data.sfxVol > 1f)
            {
                data.sfxVol = 0.8f;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Save file is broken, using defaults: " + e.Message);
            data = CreateDefaultData();
        }
    }

    public void Save()
    {
        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(filePath, json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not save: " + e.Message);
        }
    }

    private SaveData CreateDefaultData()
    {
        SaveData newData = new SaveData();

        newData.version = 1;
        newData.bestScore = 0;
        newData.musicVol = 0.8f;
        newData.sfxVol = 0.8f;
        newData.unlocked.Add(1);

        return newData;
    }


    public bool IsUnlocked(int levelNumber)
    {
        return data.unlocked.Contains(levelNumber);
    }

    public void UnlockLevel(int levelNumber)
    {
        if (data.unlocked.Contains(levelNumber) == false)
        {
            data.unlocked.Add(levelNumber);
        }
    }

    public void SubmitScore(int score)
    {
        if (score > data.bestScore)
        {
            data.bestScore = score;
        }
    }

    public void SetMusicVolume(float value)
    {
        data.musicVol = value;

        if (AudioManager.instance != null)
        {
            AudioManager.instance.SetMusicVolume(value);
        }

        Save();
    }
    public void SetSFXVolume(float value)
    {
        data.sfxVol = value;

        if (AudioManager.instance != null)
        {
            AudioManager.instance.SetSFXVolume(value);
        }

        Save();
    }

    public void ResetProgress()
    {
        float oldMusic = data.musicVol;
        float oldSFX = data.sfxVol;

        data = CreateDefaultData();

        data.musicVol = oldMusic;
        data.sfxVol = oldSFX;

        runScore = 0;
        Save();
    }


    void OnApplicationPause(bool pause)
    {
        if (pause == true)
        {
            Save();
        }
    }

    void OnApplicationQuit()
    {
        Save();
    }
}
