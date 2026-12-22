using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>Progress kept across every save and new game: trophies, marbles ever found, endings seen.</summary>
[Serializable]
public class ProfileData
{
    public int version = 1;
    public List<string> trophies = new List<string>();
    public List<string> marbles = new List<string>();
    public List<int> endings = new List<int>();
}

public static class Profile
{
    public static string RootOverride;
    static ProfileData data;
    static string FilePath => Path.Combine(RootOverride ?? SaveSystem.TestRoot ?? Application.persistentDataPath, "profile.json");

    public static ProfileData Data { get { if (data == null) Load(); return data; } }

    public static void Load()
    {
        data = null;
        foreach (var p in new[] { FilePath, FilePath + ".bak" })
        {
            if (!File.Exists(p)) continue;
            try { data = JsonUtility.FromJson<ProfileData>(File.ReadAllText(p)); if (data != null) break; }
            catch (Exception e) { Debug.LogWarning("Profile: " + p + " is damaged (" + e.Message + ")"); }
        }
        if (data == null) data = new ProfileData();
        if (data.trophies == null) data.trophies = new List<string>();
        if (data.marbles == null) data.marbles = new List<string>();
        if (data.endings == null) data.endings = new List<int>();
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            SaveSystem.WriteAtomic(FilePath, JsonUtility.ToJson(Data, true));
        }
        catch (Exception e) { Debug.LogError("Profile: could not save: " + e.Message); }
    }

    /// <summary>For tests: forget the cached profile so the next access reads the file again.</summary>
    public static void Unload() { data = null; }
}

public enum TrophyTier { Bronze, Silver, Gold }

public class TrophyDef
{
    public string id, name, description;
    public TrophyTier tier;
    public bool secret;
    public Func<WorldState, bool> earned;     // null: awarded by an event (endings)
}

/// <summary>Trophies (achievements). The watcher checks the world state; endings award theirs directly.</summary>
public static class Trophies
{
    public static event Action<TrophyDef> Unlocked;

    public static readonly List<TrophyDef> All = new List<TrophyDef>
    {
        T("lights_on", "Lights On", "Restore the Hub's power.", TrophyTier.Bronze, w => w.powerRestored),
        T("visiting_hours", "Visiting Hours", "Get out of Ward C.", TrophyTier.Bronze, w => w.Has("ward_keyring")),
        T("case_14c", "Case 14-C", "Read the court record.", TrophyTier.Bronze, w => w.Has("a2_8_read")),
        T("wired", "Wired", "Solve the basement fuse puzzle.", TrophyTier.Bronze, w => w.Has("basement_power")),
        T("closed_circuit", "Closed Circuit", "Watch the control room footage.", TrophyTier.Silver, w => w.Has("a3_6")),
        T("out_of_sight", "Out of Sight", "Hide in a locker.", TrophyTier.Bronze, w => w.hidden),
        T("lost_and_found", "Lost and Found", "Find a lost marble.", TrophyTier.Bronze, w => Marbles.Found(w) >= 1),
        T("full_set", "Full Set", "Find all twelve lost marbles.", TrophyTier.Gold, w => Marbles.Found(w) >= Marbles.Total),
        T("paper_trail", "Paper Trail", "Collect 20 documents and tapes.", TrophyTier.Silver, w => w.documents >= 20),
        T("ending_1", "It Was His", "Take it back.", TrophyTier.Gold, null, true),
        T("ending_2", "No One Called Him Cal", "Break it.", TrophyTier.Gold, null, true),
        T("ending_3", "Walk Out", "Leave with the truth.", TrophyTier.Gold, null, true),
        T("nightmare", "Nightmare", "Finish the game on Hard.", TrophyTier.Gold, null),
    };

    static TrophyDef T(string id, string name, string desc, TrophyTier tier, Func<WorldState, bool> earned, bool secret = false)
        => new TrophyDef { id = id, name = name, description = desc, tier = tier, earned = earned, secret = secret };

    public static bool Has(string id) => Profile.Data.trophies.Contains(id);
    public static int EarnedCount => All.Count(t => Has(t.id));

    public static bool Unlock(string id)
    {
        var t = All.FirstOrDefault(x => x.id == id);
        if (t == null || Has(id)) return false;
        Profile.Data.trophies.Add(id);
        Profile.Save();
        Unlocked?.Invoke(t);
        return true;
    }

    /// <summary>Checks every condition trophy; returns how many were newly earned.</summary>
    public static int Check(WorldState w)
    {
        int n = 0;
        foreach (var t in All)
            if (t.earned != null && !Has(t.id) && t.earned(w) && Unlock(t.id)) n++;
        return n;
    }

    /// <summary>Called by the ending (1 take it back, 2 break it, 3 walk out).</summary>
    public static void EndingReached(int ending)
    {
        if (!Profile.Data.endings.Contains(ending)) { Profile.Data.endings.Add(ending); Profile.Save(); }
        Unlock("ending_" + ending);
        if (Difficulty.Current == DifficultyLevel.Hard) Unlock("nightmare");
    }
}

/// <summary>The twelve Lost Marbles: ids marble_01 to marble_12, remembered as story flags.</summary>
public static class Marbles
{
    public const int Total = 12;
    public static string Id(int n) => "marble_" + n.ToString("00");
    public static int Found(WorldState w) { int c = 0; for (int i = 1; i <= Total; i++) if (w.Has(Id(i))) c++; return c; }
    public static readonly string[] Colours = { "blue", "red", "green", "amber" };
    public static string Colour(int n) => Colours[(n - 1) % Colours.Length];
}
