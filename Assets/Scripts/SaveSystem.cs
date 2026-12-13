using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Save slots: "auto" (checkpoints and wing changes) plus three manual slots (pause menu).
/// Files: persistentDataPath/saves/&lt;slot&gt;.json, with a .bak of the previous save and a .png thumbnail.
/// Writes go to a .tmp file first and are swapped in, so a crash mid-save never leaves a broken file;
/// reading falls back to the .bak. Static, so it needs no object.
///   Checkpoints call Save(id) (autosave); the pause menu calls SaveTo(slot); Continue loads the newest slot.
/// </summary>
public static class SaveSystem
{
    public const int Version = 2;
    public const string Auto = "auto", Quick = "quick";
    public static readonly string[] Slots = { "auto", "quick", "slot1", "slot2", "slot3" };
    public static readonly string[] ManualSlots = { "slot1", "slot2", "slot3" };

    /// <summary>Tests point this at a temp folder.</summary>
    public static string RootOverride;
    public static bool SkipThumbnails;

    public static event Action<string> Saved;      // slot
    public static string LastError { get; private set; }

    static PlayerSnapshot pending;

    /// <summary>The slot saved to or loaded from in this play session (null after New Game until the first save).</summary>
    public static string SessionSlot { get; private set; }

    /// <summary>Being caught: go back to this session's last save. False when this run has no save yet.</summary>
    public static bool ReloadLast()
    {
        if (SessionSlot == null || !Exists(SessionSlot)) return false;
        return Load(SessionSlot);
    }
    public static PlayerSnapshot Carried => pending;

    /// <summary>Test runs also set the SZ_TEST_DATA environment variable, which survives the Play Mode domain reload.</summary>
    public static string TestRoot => System.Environment.GetEnvironmentVariable("SZ_TEST_DATA");
    static string Root => RootOverride ?? (TestRoot != null ? Path.Combine(TestRoot, "saves") : Path.Combine(Application.persistentDataPath, "saves"));
    public static string PathFor(string slot) => Path.Combine(Root, slot + ".json");
    public static string ThumbFor(string slot) => Path.Combine(Root, slot + ".png");
    static string LegacyPath => Path.Combine(Application.persistentDataPath, "save.json");

    // ------------------------------------------------------------------ queries

    public static bool Exists() { return Newest() != null; }
    public static bool Exists(string slot) { Migrate(); return File.Exists(PathFor(slot)) || File.Exists(PathFor(slot) + ".bak"); }

    /// <summary>The slot with the most recent save, or null.</summary>
    public static string Newest()
    {
        var best = List().Where(s => s.exists && !s.damaged).OrderByDescending(s => s.savedAtUtc).FirstOrDefault();
        return best?.slot;
    }

    public static List<SlotInfo> List()
    {
        Migrate();
        var list = new List<SlotInfo>();
        foreach (var s in Slots)
        {
            var info = new SlotInfo { slot = s, exists = Exists(s) };
            if (info.exists)
            {
                info.data = Read(s);
                info.damaged = info.data == null;
                if (!info.damaged)
                {
                    if (!DateTime.TryParse(info.data.savedAt, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out info.savedAtUtc))
                        info.savedAtUtc = File.GetLastWriteTimeUtc(PathFor(s));
                }
                if (File.Exists(ThumbFor(s))) info.ThumbnailPath = ThumbFor(s);
            }
            list.Add(info);
        }
        return list;
    }

    public static void Delete(string slot)
    {
        foreach (var p in new[] { PathFor(slot), PathFor(slot) + ".bak", PathFor(slot) + ".tmp", ThumbFor(slot) })
            if (File.Exists(p)) File.Delete(p);
    }

    /// <summary>Deletes every slot (only used by tests and "delete all saves").</summary>
    public static void Delete() { foreach (var s in Slots) Delete(s); }

    // ------------------------------------------------------------------ saving

    /// <summary>Autosave (checkpoints). Kept for the old callers.</summary>
    public static void Save(string checkpointId) { SaveTo(Auto, checkpointId); }

    public static bool SaveTo(string slot, string checkpointId)
    {
        try
        {
            var data = Capture(checkpointId);
            Directory.CreateDirectory(Root);
            WriteAtomic(PathFor(slot), JsonUtility.ToJson(data, true));
            if (!SkipThumbnails) SaveThumbnail(slot);
            LastError = null;
            SessionSlot = slot;
            Saved?.Invoke(slot);
            return true;
        }
        catch (Exception e)
        {
            LastError = e.Message;
            Debug.LogError("SaveSystem: could not save " + slot + ": " + e);
            return false;
        }
    }

    public static SaveData Capture(string checkpointId)
    {
        var data = new SaveData();
        data.sceneName = SceneManager.GetActiveScene().name;
        data.checkpointId = checkpointId;
        data.savedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        data.playTime = GameSession.PlayTime;
        data.difficulty = SubjectZeroSettings.Difficulty;

        var move = UnityEngine.Object.FindFirstObjectByType<PlayerMove>();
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
        else if (pending != null) data.player = pending;

        var cm = CorruptionManager.Instance;
        if (cm != null) data.corruption = cm.value;

        var inv = FragmentInventory.Instance;
        if (inv != null) data.fragments = new List<FragmentInventory.Fragment>(inv.fragments);

        var obj = Objectives.Current(WorldState.Capture());
        if (obj != null) { data.chapter = obj.chapter; data.objective = obj.Title(WorldState.Capture()); }
        data.heldItem = HeldItem.Selected ?? "";
        data.mapFog = MapFog.Export();
        return data;
    }

    /// <summary>Write to .tmp, keep the old file as .bak, then swap the new one in.</summary>
    public static void WriteAtomic(string path, string text)
    {
        string tmp = path + ".tmp", bak = path + ".bak";
        File.WriteAllText(tmp, text);
        if (File.Exists(path))
        {
            try { File.Replace(tmp, path, bak); return; }
            catch (Exception) { File.Copy(path, bak, true); File.Delete(path); }
        }
        File.Move(tmp, path);
    }

    static void SaveThumbnail(string slot)
    {
        var cam = PlayerCamera.Get();
        if (cam == null) return;
        var rt = RenderTexture.GetTemporary(320, 180, 24);
        var old = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = old;
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(320, 180, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 320, 180), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(ThumbFor(slot), tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
    }

    // ------------------------------------------------------------------ loading

    /// <summary>The newest save (any slot), or null.</summary>
    public static SaveData Read() { var n = Newest(); return n == null ? null : Read(n); }

    /// <summary>Reads a slot; falls back to the .bak if the main file is missing or damaged. Null if neither works.</summary>
    public static SaveData Read(string slot)
    {
        Migrate();
        foreach (var p in new[] { PathFor(slot), PathFor(slot) + ".bak" })
        {
            if (!File.Exists(p)) continue;
            try
            {
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(p));
                if (d != null && !string.IsNullOrEmpty(d.sceneName)) return Upgrade(d);
            }
            catch (Exception e) { Debug.LogWarning("SaveSystem: " + p + " is damaged (" + e.Message + ")"); }
        }
        return null;
    }

    static SaveData Upgrade(SaveData d)
    {
        if (d.collected == null) d.collected = new List<string>();
        if (d.fragments == null) d.fragments = new List<FragmentInventory.Fragment>();
        if (d.mapFog == null) d.mapFog = new List<SceneFog>();
        if (d.player == null) d.player = new PlayerSnapshot();
        if (d.version < 2) { d.difficulty = SubjectZeroSettings.Difficulty; d.version = Version; }
        return d;
    }

    /// <summary>Loads the newest save. Returns false if there is none.</summary>
    public static bool Continue()
    {
        var n = Newest();
        return n != null && Load(n);
    }

    public static bool Load(string slot)
    {
        var d = Read(slot);
        if (d == null || SceneLoader.Instance == null) return false;
        Apply(d);
        SessionSlot = slot;
        Time.timeScale = 1f;
        SceneLoader.Instance.LoadAt(d.sceneName, d.playerPos, d.playerYaw);
        return true;
    }

    /// <summary>Puts the saved state back into the global systems (before the scene loads, so its objects see it in Start).</summary>
    public static void Apply(SaveData d)
    {
        var gs = GameState.Instance;
        if (gs != null)
        {
            gs.HasRecKey = d.hasRecKey;
            gs.HasFuse = d.hasFuse;
            gs.PowerRestored = d.powerRestored;
            gs.collected = new List<string>(d.collected);
        }
        var cm = CorruptionManager.Instance;
        if (cm != null) cm.SetValue(d.corruption);
        var inv = FragmentInventory.Instance;
        if (inv != null) inv.fragments = new List<FragmentInventory.Fragment>(d.fragments);
        GameSession.PlayTime = d.playTime;
        SubjectZeroSettings.Difficulty = d.difficulty;
        HeldItem.Reset();
        HeldItem.Selected = string.IsNullOrEmpty(d.heldItem) ? null : d.heldItem;
        MapFog.Import(d.mapFog);
        PlayerState.ClearHiding();
        pending = d.player;
    }

    /// <summary>Call before starting a new game: clears progress (save files stay, like any game).</summary>
    public static void NewGame()
    {
        pending = null;
        SessionSlot = null;
        var gs = GameState.Instance;
        if (gs != null) { gs.HasRecKey = false; gs.HasFuse = false; gs.PowerRestored = false; gs.collected.Clear(); }
        var cm = CorruptionManager.Instance;
        if (cm != null) cm.SetValue(0f);
        var inv = FragmentInventory.Instance;
        if (inv != null) inv.fragments.Clear();
        GameSession.PlayTime = 0f;
        HeldItem.Reset();
        HeldItem.Selected = null;
        MapFog.Clear();
        PlayerState.ClearHiding();
    }

    /// <summary>The old single save.json becomes the autosave the first time.</summary>
    static bool migrated;
    static void Migrate()
    {
        if (migrated || RootOverride != null || TestRoot != null) return;
        migrated = true;
        try
        {
            if (File.Exists(LegacyPath) && !File.Exists(PathFor(Auto)))
            {
                Directory.CreateDirectory(Root);
                File.Move(LegacyPath, PathFor(Auto));
            }
        }
        catch (Exception e) { Debug.LogWarning("SaveSystem: could not move the old save: " + e.Message); }
    }

    // ---- the flashlight, carried between scenes ----

    public static PlayerSnapshot CapturePlayer()
    {
        var fl = UnityEngine.Object.FindFirstObjectByType<FlashlightController>();
        if (fl == null) return null;
        return new PlayerSnapshot { hasFlashlight = fl.HasFlashlight, charge = fl.Charge, batteries = fl.Batteries };
    }

    public static void ApplyPlayer(PlayerSnapshot snap)
    {
        if (snap == null) return;
        var fl = UnityEngine.Object.FindFirstObjectByType<FlashlightController>();
        if (fl != null) fl.Restore(snap.hasFlashlight, snap.charge, snap.batteries);
    }

    public static PlayerSnapshot TakePending()
    {
        var p = pending;
        pending = null;
        return p;
    }
}
