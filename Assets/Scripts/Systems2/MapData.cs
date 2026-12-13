using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>World bounds of one wing's generated map image (Resources/SZ/Maps/&lt;scene&gt;.png).</summary>
[Serializable]
public class MapInfo
{
    public string scene;
    public float minX, minZ, maxX, maxZ;
    public int width, height;              // image pixels

    /// <summary>World position to 0..1 map coordinates (x right, y up = +z).</summary>
    public Vector2 ToUV(Vector3 world) => new Vector2(Mathf.InverseLerp(minX, maxX, world.x), Mathf.InverseLerp(minZ, maxZ, world.z));
    public bool Contains(Vector3 world) => world.x >= minX && world.x <= maxX && world.z >= minZ && world.z <= maxZ;
}

[Serializable]
public class MapInfoList { public List<MapInfo> maps = new List<MapInfo>(); }

public static class MapLibrary
{
    static Dictionary<string, MapInfo> infos;

    public static MapInfo Get(string scene)
    {
        if (infos == null)
        {
            infos = new Dictionary<string, MapInfo>();
            var ta = Resources.Load<TextAsset>("SZ/Maps/maps");
            if (ta != null) foreach (var m in JsonUtility.FromJson<MapInfoList>(ta.text).maps) infos[m.scene] = m;
        }
        return infos.TryGetValue(scene, out var i) ? i : null;
    }

    public static Texture2D Image(string scene) => Resources.Load<Texture2D>("SZ/Maps/" + scene);

    /// <summary>For tests.</summary>
    public static void Register(MapInfo m) { Get(m.scene); infos[m.scene] = m; }
}

/// <summary>
/// The explored part of each wing: a grid of CellSize-metre cells, revealed around the player and saved with the game.
/// </summary>
public static class MapFog
{
    public const float CellSize = 1f;
    public const float RevealRadius = 6f;

    class Grid { public int w, h; public bool[] cells; public int version; }
    static readonly Dictionary<string, Grid> grids = new Dictionary<string, Grid>();

    static Grid For(MapInfo m)
    {
        if (!grids.TryGetValue(m.scene, out var g) || g.cells == null)
        {
            int w = Mathf.Max(1, Mathf.CeilToInt((m.maxX - m.minX) / CellSize)), h = Mathf.Max(1, Mathf.CeilToInt((m.maxZ - m.minZ) / CellSize));
            g = new Grid { w = w, h = h, cells = new bool[w * h] };
            grids[m.scene] = g;
        }
        return g;
    }

    public static void Reveal(MapInfo m, Vector3 pos, float radius = RevealRadius)
    {
        var g = For(m);
        int cx = Mathf.FloorToInt((pos.x - m.minX) / CellSize), cz = Mathf.FloorToInt((pos.z - m.minZ) / CellSize);
        int r = Mathf.CeilToInt(radius / CellSize);
        bool changed = false;
        for (int z = cz - r; z <= cz + r; z++)
            for (int x = cx - r; x <= cx + r; x++)
            {
                if (x < 0 || z < 0 || x >= g.w || z >= g.h) continue;
                if ((x - cx) * (x - cx) + (z - cz) * (z - cz) > r * r) continue;
                int i = z * g.w + x;
                if (!g.cells[i]) { g.cells[i] = true; changed = true; }
            }
        if (changed) g.version++;
    }

    public static bool IsRevealed(MapInfo m, Vector3 pos)
    {
        var g = For(m);
        int x = Mathf.FloorToInt((pos.x - m.minX) / CellSize), z = Mathf.FloorToInt((pos.z - m.minZ) / CellSize);
        return x >= 0 && z >= 0 && x < g.w && z < g.h && g.cells[z * g.w + x];
    }

    public static int Version(MapInfo m) => For(m).version;

    /// <summary>Fills a texture (one pixel per cell): black where unexplored, clear where explored.</summary>
    public static void Paint(MapInfo m, Texture2D tex)
    {
        var g = For(m);
        if (tex.width != g.w || tex.height != g.h) tex.Reinitialize(g.w, g.h);
        var px = new Color32[g.w * g.h];
        for (int i = 0; i < px.Length; i++) px[i] = g.cells[i] ? new Color32(0, 0, 0, 0) : new Color32(3, 6, 7, 245);
        tex.SetPixels32(px);
        tex.Apply();
    }

    public static float ExploredFraction(MapInfo m) { var g = For(m); int n = 0; foreach (var c in g.cells) if (c) n++; return (float)n / g.cells.Length; }

    public static List<SceneFog> Export()
    {
        var list = new List<SceneFog>();
        foreach (var kv in grids)
        {
            var g = kv.Value;
            var bytes = new byte[(g.cells.Length + 7) / 8];
            for (int i = 0; i < g.cells.Length; i++) if (g.cells[i]) bytes[i >> 3] |= (byte)(1 << (i & 7));
            list.Add(new SceneFog { scene = kv.Key, width = g.w, height = g.h, bits = Convert.ToBase64String(bytes) });
        }
        return list;
    }

    public static void Import(List<SceneFog> fogs)
    {
        grids.Clear();
        if (fogs == null) return;
        foreach (var f in fogs)
        {
            if (f == null || string.IsNullOrEmpty(f.scene) || f.width <= 0 || f.height <= 0) continue;
            var g = new Grid { w = f.width, h = f.height, cells = new bool[f.width * f.height] };
            try
            {
                var bytes = Convert.FromBase64String(f.bits ?? "");
                for (int i = 0; i < g.cells.Length && (i >> 3) < bytes.Length; i++) g.cells[i] = (bytes[i >> 3] & (1 << (i & 7))) != 0;
            }
            catch (FormatException) { }
            grids[f.scene] = g;
        }
    }

    public static void Clear() { grids.Clear(); }
}
