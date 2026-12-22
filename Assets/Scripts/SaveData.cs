using System.Collections.Generic;
using UnityEngine;

/// <summary>The flashlight state, carried between scenes and saved.</summary>
[System.Serializable]
public class PlayerSnapshot
{
    public bool hasFlashlight;
    public float charge;
    public int batteries;
}

/// <summary>The explored part of one wing's map (1 bit per map cell, Base64).</summary>
[System.Serializable]
public class SceneFog
{
    public string scene;
    public int width, height;
    public string bits;
}

/// <summary>Everything the game saves. Add a field here when you add something that must survive Continue.</summary>
[System.Serializable]
public class SaveData
{
    public int version = SaveSystem.Version;
    public string sceneName;
    public string checkpointId;
    public Vector3 playerPos;
    public float playerYaw;

    public bool hasRecKey;
    public bool hasFuse;
    public bool powerRestored;
    public List<string> collected = new List<string>();   // story flags and one-off pickups already taken

    public PlayerSnapshot player = new PlayerSnapshot();
    public float corruption;
    public List<FragmentInventory.Fragment> fragments = new List<FragmentInventory.Fragment>();

    // ---- added in version 2 (save slots)
    public string savedAt;            // ISO 8601, UTC
    public float playTime;            // seconds
    public int difficulty = 1;
    public string chapter = "";
    public string objective = "";
    public string heldItem = "";
    public List<SceneFog> mapFog = new List<SceneFog>();
}

/// <summary>What a save-slot card shows, read without loading the game.</summary>
public class SlotInfo
{
    public string slot;
    public bool exists, damaged;
    public SaveData data;
    public System.DateTime savedAtUtc;
    public string ThumbnailPath;
    public string Title => slot == "auto" ? "AUTOSAVE" : slot == "quick" ? "QUICKSAVE" : "SLOT " + slot.Substring(4);
}
