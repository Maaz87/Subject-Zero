using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One step of the story. Done is read from the world state (story flags), never stored separately.</summary>
public class Objective
{
    public string id, chapter, title, hint;
    public Func<WorldState, bool> done;
    public Func<WorldState, Vector2Int> progress;   // (have, need) or (0,0) for none
    public string[] markers = new string[0];        // scene object names the map marks (first one found in the open wing)

    public string Title(WorldState w)
    {
        if (progress == null) return title;
        var p = progress(w);
        return p.y > 0 ? title + "  (" + p.x + "/" + p.y + ")" : title;
    }
}

/// <summary>
/// The main objectives in story order. The current one is the first that is not done; an objective also counts
/// as done when any later one is, so loading a wing directly or an old save never shows a stale goal.
/// </summary>
public static class Objectives
{
    public const string Prologue = "Prologue: The Hub", Ch1 = "Chapter 1: Ward C", Ch2 = "Chapter 2: The Staff Wing",
                        Ch3 = "Chapter 3: Treatment", Ch4 = "Chapter 4: The Procedure";

    static readonly string[] Fuses = { "fuse_pump", "fuse_lights", "fuse_doors" };
    static readonly string[] Sessions = { "a3_1", "a3_2", "a3_3", "a3_4", "a3_5" };

    public static readonly List<Objective> All = new List<Objective>
    {
        O("free", Prologue, "Free yourself", "You hang by the ankles. Swing to the tray in front of you and take what is on it.", w => w.Has("woke_free")),
        O("light", Prologue, "Find a light", "Something on the desks of the Hub might still work.", w => w.hasFlashlight, "FlashlightPickup"),
        O("rec_key", Prologue, "Find the REC. key", "Keys were kept on the board by reception.", w => w.hasRecKey, "REC_Key", "Prop_KeyBoard"),
        O("fuse", Prologue, "Find a fuse", "The Records room is open now. Search it.", w => w.hasFuse, "Fuse"),
        O("power", Prologue, "Restore the power", "Put the fuse in the fuse box.", w => w.powerRestored, "Fuse box"),
        O("ward", Prologue, "Get past the Ward C shutter", "The power is back. Raise the shutter at the far end of the Hub.", w => w.Has(WorldState.Visited("Ward")), "Ward shutter"),
        O("ward_out", Ch1, "Find a way out of Ward C", "The key cabinet in the nurses' station has a four-digit lock. The plate under it says DDMM.", w => w.Has("ward_keyring"), "Key cabinet"),
        O("staff", Ch1, "Open the staff door in Records", "Go back to the Hub through the Records corridor.", w => w.Has(WorldState.Visited("Staff")), "Exit_ToStaff (door)", "Exit_ToRecords (door)"),
        O("doctor", Ch2, "Find Dr. Vance's office", "The office is through the door at the end of the staff corridor.", w => w.Has(WorldState.Visited("Doctor")), "Exit_ToDoctor (door)"),
        O("arch_key", Ch2, "Find the archive key", "Check Dr. Vance's desk.", w => w.Has("arch_key"), "ARCH. key (take)"),
        O("drawer", Ch2, "Open drawer 14-C in the Archive", "The archive is behind the locked door in the office.", w => w.Has("a2_8_read"), "Drawer 14-C (A2-8 court record)"),
        O("basement", Ch2, "Get down to the basement", "The stairs are off the landing at the end of the staff corridor.", w => w.Has(WorldState.Visited("Basement")), "Exit_ToBasement (door)"),
        P("fuses", Ch2, "Collect the three fuses", "The fuses are somewhere in the staff wing: the break room, the security desk and the landing.", w => w.Count(Fuses) == 3 || w.Has("basement_power"), w => new Vector2Int(w.Count(Fuses), 3), "Fuse PUMP (take)", "Fuse LIGHTS (take)", "Fuse DOORS (take)"),
        O("basement_power", Ch2, "Restore the basement power", "The reset card in the security office gives the order.", w => w.Has("basement_power"), "Fuse box (3 slots)"),
        O("treatment", Ch3, "Enter the Treatment wing", "The Treatment door in the Hub has power now.", w => w.Has(WorldState.Visited("Treatment")), "Exit_ToTreatment (door)"),
        P("sessions", Ch3, "Piece together the sessions", "Tapes and papers are in the recovery room, the session room and the control room.", w => w.Count(Sessions) == 5, w => new Vector2Int(w.Count(Sessions), 5)),
        O("footage", Ch3, "Watch the control room footage", "The monitor on the cart in the control room.", w => w.Has("a3_6"), "Monitor and VCR (A3-6)"),
        O("procedure", Ch4, "Enter the Procedure wing", "The way on is through the control room.", w => w.Has(WorldState.Visited("Procedure")), "Exit_ToProcedure (door)"),
        O("floor", Ch4, "Go down to the procedure floor", "Follow the ramps down from the gallery.", w => w.Has("a3_8_done"), "Procedure Room"),
        O("decide", Ch4, "Decide", "Three things in the room can end this.", w => false, "Dials"),
    };

    static Objective O(string id, string ch, string title, string hint, Func<WorldState, bool> done, params string[] markers)
        => new Objective { id = id, chapter = ch, title = title, hint = hint, done = done, markers = markers };

    static Objective P(string id, string ch, string title, string hint, Func<WorldState, bool> done, Func<WorldState, Vector2Int> prog, params string[] markers)
        => new Objective { id = id, chapter = ch, title = title, hint = hint, done = done, progress = prog, markers = markers };

    /// <summary>Index of the last objective whose own condition holds (-1 if none).</summary>
    public static int Furthest(WorldState w)
    {
        for (int i = All.Count - 1; i >= 0; i--) if (All[i].done(w)) return i;
        return -1;
    }

    public static bool IsDone(int index, WorldState w) => index <= Furthest(w);

    public static int CurrentIndex(WorldState w) => Mathf.Min(Furthest(w) + 1, All.Count - 1);

    public static Objective Current(WorldState w) => All[CurrentIndex(w)];

    public static Objective Find(string id) => All.Find(o => o.id == id);
}
