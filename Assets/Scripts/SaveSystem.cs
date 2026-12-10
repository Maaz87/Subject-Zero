using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Saves and loads the game as one JSON file in Application.persistentDataPath.
/// Static, so it needs no object. Checkpoints call Save(); the Continue button calls Continue();
/// the New Game button calls NewGame().
/// NOTE: it calls FlashlightController.Restore(...). Add that method to your FlashlightController (see the reply).
/// </summary>
public static class SaveSystem
{
    static PlayerSnapshot pending;

    static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

    public static bool Exists() { return File.Exists(FilePath); }

    public static void Delete()
    {
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }

    // ---- saving ----

    public static void Save(string checkpointId)
    {
        var data = new SaveData();
        data.sceneName = SceneManager.GetActiveScene().name;
        data.checkpointId = checkpointId;

        var move = Object.FindFirstObjectByType<PlayerMove>();
        if (move != null)
        {
            data.playerPos = move.transform.position;
            data.playerYaw = move.transform.eulerAngles.y;
        }

        var gs = GameState.Instance;
        if (gs != null)
        {
            data.hasRecKey = gs.HasRecKey;
            data.hasFuse = gs.HasFuse;
            data.powerRestored = gs.PowerRestored;
            data.collected = new List<string>(gs.collected);
        }

        var snap = CapturePlayer();
        if (snap != null) data.player = snap;

        var cm = CorruptionManager.Instance;
        if (cm != null) data.corruption = cm.value;

        var inv = FragmentInventory.Instance;
        if (inv != null) data.fragments = new List<FragmentInventory.Fragment>(inv.fragments);

        File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
    }

    // ---- loading ----

    public static SaveData Read()
    {
        if (!Exists()) return null;
        return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
    }

    /// <summary>Loads the saved game. Returns false if there is no save.</summary>
    public static bool Continue()
    {
        var d = Read();
        if (d == null || SceneLoader.Instance == null) return false;

        // Restore the global state first, so scene objects see it in their Start.
        var gs = GameState.Instance;
        if (gs != null)
        {
            gs.HasRecKey = d.hasRecKey;
            gs.HasFuse = d.hasFuse;
            gs.PowerRestored = d.powerRestored;
            gs.collected = d.collected != null ? new List<string>(d.collected) : new List<string>();
        }
        var cm = CorruptionManager.Instance;
        if (cm != null) cm.SetValue(d.corruption);
        var inv = FragmentInventory.Instance;
        if (inv != null) inv.fragments = new List<FragmentInventory.Fragment>(d.fragments);

        pending = d.player;
        SceneLoader.Instance.LoadAt(d.sceneName, d.playerPos, d.playerYaw);
        return true;
    }

    /// <summary>Call before starting a new game: clears progress and the save file.</summary>
    public static void NewGame()
    {
        Delete();
        pending = null;
        var gs = GameState.Instance;
        if (gs != null) { gs.HasRecKey = false; gs.HasFuse = false; gs.PowerRestored = false; gs.collected.Clear(); }
        var cm = CorruptionManager.Instance;
        if (cm != null) cm.SetValue(0f);
        var inv = FragmentInventory.Instance;
        if (inv != null) inv.fragments.Clear();
    }

    // ---- the flashlight, carried between scenes ----

    public static PlayerSnapshot CapturePlayer()
    {
        var fl = Object.FindFirstObjectByType<FlashlightController>();
        if (fl == null) return null;
        return new PlayerSnapshot { hasFlashlight = fl.HasFlashlight, charge = fl.Charge, batteries = fl.Batteries };
    }

    public static void ApplyPlayer(PlayerSnapshot snap)
    {
        if (snap == null) return;
        var fl = Object.FindFirstObjectByType<FlashlightController>();
        if (fl != null) fl.Restore(snap.hasFlashlight, snap.charge, snap.batteries);
    }

    public static PlayerSnapshot TakePending()
    {
        var p = pending;
        pending = null;
        return p;
    }
}
