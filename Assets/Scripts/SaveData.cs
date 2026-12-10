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

/// <summary>Everything the game saves. Add a field here when you add something that must survive Continue.</summary>
[System.Serializable]
public class SaveData
{
    public string sceneName;
    public string checkpointId;
    public Vector3 playerPos;
    public float playerYaw;

    public bool hasRecKey;
    public bool hasFuse;
    public bool powerRestored;
    public List<string> collected = new List<string>();   // one-off pickups already taken

    public PlayerSnapshot player = new PlayerSnapshot();
    public float corruption;
    public List<FragmentInventory.Fragment> fragments = new List<FragmentInventory.Fragment>();
}
