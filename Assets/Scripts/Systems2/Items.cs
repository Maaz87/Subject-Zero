using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum ItemKind { Tool, Key, Puzzle, Throwable }

/// <summary>One kind of item the player can carry. The icon is Resources/SZ/Icons/&lt;icon&gt;.</summary>
public class ItemDef
{
    public string id, name, description, icon, useHint;
    public ItemKind kind;
    public Func<WorldState, int> count;     // 0 = not carried
}

/// <summary>
/// Every item, described once. What the player carries is read from the systems that own each item
/// (flashlight, GameState flags, the tin), so saving and loading can never duplicate or lose one.
/// </summary>
public static class Items
{
    public static readonly List<ItemDef> All = new List<ItemDef>
    {
        I("flashlight", "Flashlight", "A heavy rubber torch. The batteries do not last.", "flashlight", "[F] Light   [R] Swap battery   [H] Hands free", ItemKind.Tool, w => w.hasFlashlight ? 1 : 0),
        I("battery", "Battery", "Spare cell for the flashlight. Press R to swap when the light runs low.", "battery", "Hold the flashlight, then [R] to swap", ItemKind.Tool, w => w.batteries),
        I("tin", "Tin can", "Empty and rattling. Throw it and something will go to the noise.", "tin", "[Left click] Throw", ItemKind.Throwable, w => w.tinInHand ? 1 : 0),
        I("rec_key", "REC. Key", "Brass key on a paper tag: RECORDS.", "rec_key", "Opens its door when you use the door", ItemKind.Key, w => w.hasRecKey && !w.Has(WorldState.Visited("Ward")) ? 1 : 0),
        I("hub_fuse", "Fuse", "A ceramic cartridge fuse. The Hub's fuse box is missing one.", "fuse", "Use the fuse box", ItemKind.Puzzle, w => w.hasFuse && !w.powerRestored ? 1 : 0),
        I("keyring", "Ward keyring", "Six keys on a steel ring, taken from the nurses' cabinet. One is stamped STAFF.", "keyring", "Opens the staff door in Records", ItemKind.Key, w => w.Has("ward_keyring") && !w.Has(WorldState.Visited("Staff")) ? 1 : 0),
        I("arch_key", "ARCH. Key", "Dr. Vance's key to the archive, tag worn soft.", "arch_key", "Opens the Archive door", ItemKind.Key, w => w.Has("arch_key") && !w.Has("a2_8_read") ? 1 : 0),
        I("fuse_pump", "Fuse: PUMP", "Basement fuse, labelled PUMP.", "fuse_pump", "Use the basement fuse box", ItemKind.Puzzle, w => w.Has("fuse_pump") && !w.Has("basement_power") ? 1 : 0),
        I("fuse_lights", "Fuse: LIGHTS", "Basement fuse, labelled LIGHTS.", "fuse_lights", "Use the basement fuse box", ItemKind.Puzzle, w => w.Has("fuse_lights") && !w.Has("basement_power") ? 1 : 0),
        I("fuse_doors", "Fuse: DOORS", "Basement fuse, labelled DOORS.", "fuse_doors", "Use the basement fuse box", ItemKind.Puzzle, w => w.Has("fuse_doors") && !w.Has("basement_power") ? 1 : 0),
    };

    static ItemDef I(string id, string name, string desc, string icon, string use, ItemKind kind, Func<WorldState, int> count)
        => new ItemDef { id = id, name = name, description = desc, icon = icon, useHint = use, kind = kind, count = count };

    public static ItemDef Find(string id) => All.FirstOrDefault(i => i.id == id);

    /// <summary>The items carried now, in display order, with their counts.</summary>
    public static List<KeyValuePair<ItemDef, int>> Carried(WorldState w)
    {
        var list = new List<KeyValuePair<ItemDef, int>>();
        foreach (var i in All) { int n = i.count(w); if (n > 0) list.Add(new KeyValuePair<ItemDef, int>(i, n)); }
        return list;
    }

    static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
    public static Sprite Icon(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (!icons.TryGetValue(name, out var s) || s == null) icons[name] = s = Resources.Load<Sprite>("SZ/Icons/" + name);
        return s;
    }
}

/// <summary>
/// The item "in hand" shown on the HUD. Picking something up puts it in hand; the mouse wheel or 1 to 4 change it.
/// The tin can only be thrown while it is the item in hand.
/// </summary>
public static class HeldItem
{
    public static string Selected;
    /// <summary>Hands free (H): nothing is held, though Selected remembers what to take out again.</summary>
    public static bool EmptyHands;
    public static event Action<ItemDef> Picked;      // a new item arrived (the HUD shows a toast)

    static HashSet<string> last = new HashSet<string>();
    static Dictionary<string, int> lastCount = new Dictionary<string, int>();
    static bool primed;

    /// <summary>Call every frame or so; returns the item in hand (null when empty).</summary>
    public static ItemDef Refresh(WorldState w, bool announce = true)
    {
        var carried = Items.Carried(w);
        var now = new HashSet<string>(carried.Select(c => c.Key.id));
        foreach (var c in carried)
        {
            lastCount.TryGetValue(c.Key.id, out int before);
            bool isNew = !last.Contains(c.Key.id) || c.Value > before;
            if (isNew && primed)
            {
                if (c.Key.kind != ItemKind.Tool || c.Key.id == "flashlight") { Selected = c.Key.id; EmptyHands = false; }
                if (announce) Picked?.Invoke(c.Key);
            }
        }
        last = now;
        lastCount = carried.ToDictionary(c => c.Key.id, c => c.Value);
        primed = true;
        if (Selected != null && !now.Contains(Selected)) Selected = null;
        if (Selected == null && carried.Count > 0) Selected = (now.Contains("flashlight") ? "flashlight" : carried[0].Key.id);
        return Selected == null || EmptyHands ? null : Items.Find(Selected);
    }

    /// <summary>This item is the one in hand right now.</summary>
    public static bool InHand(string id) => !EmptyHands && Selected == id;

    /// <summary>H: put everything away, or take the last item out again.</summary>
    public static void ToggleEmpty() { EmptyHands = !EmptyHands; }

    /// <summary>Forget what was carried (new game, load) so nothing is announced as new.</summary>
    public static void Reset() { primed = false; last.Clear(); lastCount.Clear(); EmptyHands = false; }

    public static void Cycle(WorldState w, int dir)
    {
        var carried = Items.Carried(w);
        if (carried.Count == 0) return;
        int i = carried.FindIndex(c => c.Key.id == Selected);
        if (EmptyHands) { EmptyHands = false; return; }        // the wheel takes the last item out again
        i = (i + dir + carried.Count) % carried.Count;
        Selected = carried[i].Key.id;
    }

    public static void Pick(WorldState w, int index)
    {
        var carried = Items.Carried(w);
        if (index >= 0 && index < carried.Count) { Selected = carried[index].Key.id; EmptyHands = false; }
    }

    public static bool CanThrow => !EmptyHands && Selected == "tin";
}
