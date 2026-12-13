using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A snapshot of everything the objectives, inventory and trophies need to know, read from the systems that
/// own it (GameState, FlashlightController, ThrowableDecoy, FragmentInventory). Plain data, so tests can build one.
/// </summary>
public class WorldState
{
    public readonly HashSet<string> flags = new HashSet<string>();
    public bool hasFlashlight, hasRecKey, hasFuse, powerRestored, tinInHand, hidden;
    public int batteries, documents;
    public float charge;

    public bool Has(string flag) => flags.Contains(flag);
    public int Count(params string[] f) { int n = 0; foreach (var x in f) if (flags.Contains(x)) n++; return n; }

    public static string Visited(string scene) => "visited_" + scene;

    public static WorldState Capture()
    {
        var w = new WorldState();
        var gs = GameState.Instance;
        if (gs != null)
        {
            foreach (var c in gs.collected) w.flags.Add(c);
            w.hasRecKey = gs.HasRecKey; w.hasFuse = gs.HasFuse; w.powerRestored = gs.PowerRestored;
        }
        var fl = Object.FindFirstObjectByType<FlashlightController>();
        if (fl != null) { w.hasFlashlight = fl.HasFlashlight; w.batteries = fl.Batteries; w.charge = fl.Charge; }
        else if (SaveSystem.Carried != null) { w.hasFlashlight = SaveSystem.Carried.hasFlashlight; w.batteries = SaveSystem.Carried.batteries; w.charge = SaveSystem.Carried.charge; }
        w.tinInHand = ThrowableDecoy.Held != null;
        w.hidden = PlayerState.IsHidden;
        if (FragmentInventory.Instance != null) w.documents = FragmentInventory.Instance.fragments.Count;
        return w;
    }
}
