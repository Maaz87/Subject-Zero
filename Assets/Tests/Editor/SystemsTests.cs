using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Edit-mode tests for the save, objective, inventory, trophy, collectible, map and settings systems.
/// Run them in Window > General > Test Runner > EditMode.
/// </summary>
public class SaveSystemTests
{
    string dir;

    [SetUp]
    public void SetUp()
    {
        dir = Path.Combine(Path.GetTempPath(), "SZTests_" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        SaveSystem.RootOverride = dir;
        SaveSystem.SkipThumbnails = true;
    }

    [TearDown]
    public void TearDown()
    {
        SaveSystem.RootOverride = null;
        SaveSystem.SkipThumbnails = false;
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
    }

    static SaveData Make(string scene, string when, float play = 10f)
    {
        return new SaveData { sceneName = scene, savedAt = when, playTime = play, collected = new List<string> { "ward_keyring", "marble_03" }, playerPos = new Vector3(1, 2, 3), playerYaw = 90, difficulty = 2, chapter = "c", objective = "o" };
    }

    static void Write(string slot, SaveData d) => SaveSystem.WriteAtomic(SaveSystem.PathFor(slot), JsonUtility.ToJson(d));

    [Test]
    public void RoundTripKeepsEveryField()
    {
        Write("slot1", Make("Ward", "2026-12-13T10:00:00Z", 125f));
        var d = SaveSystem.Read("slot1");
        Assert.IsNotNull(d);
        Assert.AreEqual("Ward", d.sceneName);
        Assert.AreEqual(new Vector3(1, 2, 3), d.playerPos);
        Assert.AreEqual(90f, d.playerYaw);
        Assert.AreEqual(125f, d.playTime);
        Assert.AreEqual(2, d.difficulty);
        CollectionAssert.AreEqual(new[] { "ward_keyring", "marble_03" }, d.collected);
    }

    [Test]
    public void ContinuePicksTheNewestSlot()
    {
        Write("auto", Make("Ward", "2026-12-13T10:00:00Z"));
        Write("slot2", Make("Staff", "2026-12-13T11:00:00Z"));
        Write("slot3", Make("Doctor", "2026-12-12T09:00:00Z"));
        Assert.AreEqual("slot2", SaveSystem.Newest());
        Assert.AreEqual("Staff", SaveSystem.Read().sceneName);
        Assert.IsTrue(SaveSystem.Exists());
    }

    [Test]
    public void NoSavesMeansNoContinue()
    {
        Assert.IsFalse(SaveSystem.Exists());
        Assert.IsNull(SaveSystem.Newest());
        Assert.AreEqual(5, SaveSystem.List().Count);
        Assert.IsTrue(SaveSystem.List().All(s => !s.exists));
    }

    [Test]
    public void OverwriteKeepsABackup()
    {
        Write("slot1", Make("Ward", "2026-12-13T10:00:00Z"));
        Write("slot1", Make("Basement", "2026-12-13T12:00:00Z"));
        Assert.AreEqual("Basement", SaveSystem.Read("slot1").sceneName);
        Assert.IsTrue(File.Exists(SaveSystem.PathFor("slot1") + ".bak"));
        Assert.IsFalse(File.Exists(SaveSystem.PathFor("slot1") + ".tmp"));
    }

    [Test]
    public void DamagedFileFallsBackToTheBackup()
    {
        Write("slot1", Make("Ward", "2026-12-13T10:00:00Z"));
        Write("slot1", Make("Basement", "2026-12-13T12:00:00Z"));
        File.WriteAllText(SaveSystem.PathFor("slot1"), "{ this is not json");
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
        var d = SaveSystem.Read("slot1");
        Assert.IsNotNull(d, "the .bak should be used");
        Assert.AreEqual("Ward", d.sceneName);
    }

    [Test]
    public void DamagedWithoutBackupShowsAsDamaged()
    {
        File.WriteAllText(SaveSystem.PathFor("slot2"), "garbage");
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
        var info = SaveSystem.List().First(s => s.slot == "slot2");
        Assert.IsTrue(info.exists);
        Assert.IsTrue(info.damaged);
        Assert.IsNull(SaveSystem.Newest(), "a damaged slot is never offered to Continue");
    }

    [Test]
    public void DeleteRemovesTheSlotAndItsFiles()
    {
        Write("slot3", Make("Ward", "2026-12-13T10:00:00Z"));
        Write("slot3", Make("Ward", "2026-12-13T11:00:00Z"));
        File.WriteAllBytes(SaveSystem.ThumbFor("slot3"), new byte[] { 1, 2, 3 });
        SaveSystem.Delete("slot3");
        Assert.IsFalse(SaveSystem.Exists("slot3"));
        Assert.IsFalse(File.Exists(SaveSystem.ThumbFor("slot3")));
    }

    [Test]
    public void OldVersionOneSavesAreUpgraded()
    {
        File.WriteAllText(SaveSystem.PathFor("auto"), "{\"sceneName\":\"Ward\",\"checkpointId\":\"x\",\"hasRecKey\":true}");
        var d = SaveSystem.Read("auto");
        Assert.IsNotNull(d);
        Assert.AreEqual(SaveSystem.Version, d.version);
        Assert.IsNotNull(d.collected);
        Assert.IsNotNull(d.fragments);
        Assert.IsNotNull(d.mapFog);
        Assert.IsTrue(d.hasRecKey);
    }

    [Test]
    public void ApplyRestoresPlayTimeHeldItemAndFog()
    {
        var m = new MapInfo { scene = "TestWing", minX = 0, minZ = 0, maxX = 20, maxZ = 20 };
        MapLibrary.Register(m);
        MapFog.Clear();
        MapFog.Reveal(m, new Vector3(5, 0, 5));
        var d = Make("Ward", "2026-12-13T10:00:00Z", 321f);
        d.heldItem = "flashlight";
        d.mapFog = MapFog.Export();
        MapFog.Clear();
        int diff = SubjectZeroSettings.Difficulty;
        SaveSystem.Apply(d);
        Assert.AreEqual(321f, GameSession.PlayTime);
        Assert.AreEqual("flashlight", HeldItem.Selected);
        Assert.IsTrue(MapFog.IsRevealed(m, new Vector3(5, 0, 5)));
        Assert.IsFalse(MapFog.IsRevealed(m, new Vector3(18, 0, 18)));
        SubjectZeroSettings.Difficulty = diff;
        SaveSystem.NewGame();
        Assert.AreEqual(0f, GameSession.PlayTime);
        Assert.IsNull(SaveSystem.SessionSlot);
    }
}

public class ObjectiveTests
{
    static WorldState W(params string[] flags) { var w = new WorldState(); foreach (var f in flags) w.flags.Add(f); return w; }

    [Test] public void FreshGameStartsWithFreeYourself()
    {
        var w = W(); Assert.AreEqual("free", Objectives.Current(w).id);
        w.flags.Add("woke_free"); Assert.AreEqual("light", Objectives.Current(w).id);
    }

    [Test]
    public void ObjectivesAdvanceInOrder()
    {
        var w = W(); w.hasFlashlight = true;
        Assert.AreEqual("rec_key", Objectives.Current(w).id);
        w.hasRecKey = true; Assert.AreEqual("fuse", Objectives.Current(w).id);
        w.hasFuse = true; Assert.AreEqual("power", Objectives.Current(w).id);
        w.powerRestored = true; Assert.AreEqual("ward", Objectives.Current(w).id);
        w.flags.Add("visited_Ward"); Assert.AreEqual("ward_out", Objectives.Current(w).id);
    }

    [Test]
    public void ALaterObjectiveMarksEarlierOnesDone()
    {
        var w = W("visited_Staff");        // e.g. starting the Staff wing directly
        Assert.AreEqual("doctor", Objectives.Current(w).id);
        Assert.IsTrue(Objectives.IsDone(0, w), "Find a light counts as done");
    }

    [Test]
    public void ProgressCountsShowInTheTitle()
    {
        var w = W("visited_Basement", "fuse_pump", "fuse_doors");
        var o = Objectives.Current(w);
        Assert.AreEqual("fuses", o.id);
        StringAssert.Contains("(2/3)", o.Title(w));
        w.flags.Add("fuse_lights");
        Assert.AreEqual("basement_power", Objectives.Current(w).id);
    }

    [Test]
    public void SessionsNeedAllFive()
    {
        var w = W("visited_Treatment", "a3_1", "a3_2", "a3_3", "a3_4");
        Assert.AreEqual("sessions", Objectives.Current(w).id);
        w.flags.Add("a3_5");
        Assert.AreEqual("footage", Objectives.Current(w).id);
    }

    [Test]
    public void TheLastObjectiveNeverCompletes()
    {
        var w = W("a3_8_done");
        Assert.AreEqual("decide", Objectives.Current(w).id);
        Assert.AreEqual(Objectives.All.Count - 1, Objectives.CurrentIndex(w));
    }

    [Test]
    public void EveryObjectiveHasTextAndAChapter()
    {
        foreach (var o in Objectives.All)
        {
            Assert.IsFalse(string.IsNullOrEmpty(o.title), o.id);
            Assert.IsFalse(string.IsNullOrEmpty(o.hint), o.id);
            Assert.IsFalse(string.IsNullOrEmpty(o.chapter), o.id);
        }
        Assert.AreEqual(Objectives.All.Count, Objectives.All.Select(o => o.id).Distinct().Count(), "ids are unique");
    }
}

public class InventoryTests
{
    [SetUp] public void SetUp() { HeldItem.Reset(); HeldItem.Selected = null; }

    [Test]
    public void CarriedItemsFollowTheWorld()
    {
        var w = new WorldState { hasFlashlight = true, batteries = 2 };
        var ids = Items.Carried(w).Select(c => c.Key.id).ToList();
        CollectionAssert.AreEqual(new[] { "flashlight", "battery" }, ids);
        Assert.AreEqual(2, Items.Carried(w)[1].Value);
    }

    [Test]
    public void KeysLeaveTheInventoryOnceUsed()
    {
        var w = new WorldState(); w.flags.Add("ward_keyring");
        Assert.IsTrue(Items.Carried(w).Any(c => c.Key.id == "keyring"));
        w.flags.Add("visited_Staff");
        Assert.IsFalse(Items.Carried(w).Any(c => c.Key.id == "keyring"));
        w.flags.Add("fuse_pump");
        Assert.IsTrue(Items.Carried(w).Any(c => c.Key.id == "fuse_pump"));
        w.flags.Add("basement_power");
        Assert.IsFalse(Items.Carried(w).Any(c => c.Key.id == "fuse_pump"));
    }

    [Test]
    public void PickingSomethingUpPutsItInHand()
    {
        var w = new WorldState { hasFlashlight = true };
        HeldItem.Refresh(w);
        Assert.AreEqual("flashlight", HeldItem.Selected);
        ItemDef announced = null;
        System.Action<ItemDef> h = i => announced = i;
        HeldItem.Picked += h;
        w.tinInHand = true;
        HeldItem.Refresh(w);
        HeldItem.Picked -= h;
        Assert.AreEqual("tin", HeldItem.Selected);
        Assert.IsTrue(HeldItem.CanThrow);
        Assert.AreEqual("tin", announced.id);
    }

    [Test]
    public void CyclingWrapsAround()
    {
        var w = new WorldState { hasFlashlight = true, batteries = 1, tinInHand = true };
        HeldItem.Refresh(w, false);
        HeldItem.Selected = "flashlight";
        HeldItem.Cycle(w, 1); Assert.AreEqual("battery", HeldItem.Selected);
        HeldItem.Cycle(w, 1); Assert.AreEqual("tin", HeldItem.Selected);
        HeldItem.Cycle(w, 1); Assert.AreEqual("flashlight", HeldItem.Selected);
        HeldItem.Cycle(w, -1); Assert.AreEqual("tin", HeldItem.Selected);
        Assert.IsTrue(HeldItem.CanThrow);
        HeldItem.Pick(w, 0);
        Assert.IsFalse(HeldItem.CanThrow, "the tin is only thrown while it is in hand");
    }

    [Test]
    public void LosingTheItemInHandSelectsAnother()
    {
        var w = new WorldState { hasFlashlight = true, tinInHand = true };
        HeldItem.Refresh(w, false);
        HeldItem.Selected = "tin";
        w.tinInHand = false;
        HeldItem.Refresh(w, false);
        Assert.AreEqual("flashlight", HeldItem.Selected);
    }

    [Test]
    public void EveryItemHasAnIcon()
    {
        foreach (var i in Items.All) Assert.IsNotNull(Items.Icon(i.icon), "icon for " + i.id);
        foreach (var c in Marbles.Colours) Assert.IsNotNull(Items.Icon("marble_" + c));
        foreach (var t in new[] { "bronze", "silver", "gold" }) Assert.IsNotNull(Items.Icon("medal_" + t));
    }
}

public class TrophyTests
{
    string dir;

    [SetUp]
    public void SetUp()
    {
        dir = Path.Combine(Path.GetTempPath(), "SZProfile_" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        Profile.RootOverride = dir;
        Profile.Unload();
    }

    [TearDown]
    public void TearDown()
    {
        Profile.RootOverride = null;
        Profile.Unload();
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
    }

    [Test]
    public void ConditionTrophiesUnlockOnceAndPersist()
    {
        var w = new WorldState { powerRestored = true };
        var got = new List<string>();
        System.Action<TrophyDef> h = t => got.Add(t.id);
        Trophies.Unlocked += h;
        Assert.AreEqual(1, Trophies.Check(w));
        Assert.AreEqual(0, Trophies.Check(w), "never twice");
        Trophies.Unlocked -= h;
        CollectionAssert.AreEqual(new[] { "lights_on" }, got);
        Profile.Unload();
        Assert.IsTrue(Trophies.Has("lights_on"), "read back from profile.json");
    }

    [Test]
    public void MarbleTrophies()
    {
        var w = new WorldState();
        for (int i = 1; i <= 11; i++) w.flags.Add(Marbles.Id(i));
        Trophies.Check(w);
        Assert.IsTrue(Trophies.Has("lost_and_found"));
        Assert.IsFalse(Trophies.Has("full_set"));
        w.flags.Add(Marbles.Id(12));
        Trophies.Check(w);
        Assert.IsTrue(Trophies.Has("full_set"));
    }

    [Test]
    public void EndingsAreRecorded()
    {
        Trophies.EndingReached(2);
        Trophies.EndingReached(2);
        Assert.IsTrue(Trophies.Has("ending_2"));
        CollectionAssert.AreEqual(new[] { 2 }, Profile.Data.endings);
    }

    [Test]
    public void DamagedProfileStartsEmpty()
    {
        File.WriteAllText(Path.Combine(dir, "profile.json"), "{{{");
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
        Profile.Load();
        Assert.AreEqual(0, Profile.Data.trophies.Count);
    }
}

public class MapAndCollectibleTests
{
    static readonly string[] Wings = { "Level_Demo", "Ward", "Staff", "Doctor", "Basement", "Treatment", "Procedure" };

    [Test]
    public void EveryWingHasAMap()
    {
        foreach (var s in Wings)
        {
            var m = MapLibrary.Get(s);
            Assert.IsNotNull(m, "map info for " + s);
            Assert.IsNotNull(MapLibrary.Image(s), "map image for " + s);
            Assert.Greater(m.maxX, m.minX); Assert.Greater(m.maxZ, m.minZ);
        }
    }

    [Test]
    public void MapCoordinates()
    {
        var m = new MapInfo { scene = "T", minX = -10, minZ = 0, maxX = 10, maxZ = 40 };
        Assert.AreEqual(new Vector2(0, 0), m.ToUV(new Vector3(-10, 5, 0)));
        Assert.AreEqual(new Vector2(1, 1), m.ToUV(new Vector3(10, 5, 40)));
        Assert.AreEqual(new Vector2(0.5f, 0.25f), m.ToUV(new Vector3(0, 0, 10)));
        Assert.IsFalse(m.Contains(new Vector3(11, 0, 0)));
    }

    [Test]
    public void FogRevealsAroundAPointAndSurvivesExport()
    {
        var m = new MapInfo { scene = "FogWing", minX = 0, minZ = 0, maxX = 30, maxZ = 30 };
        MapFog.Clear();
        Assert.AreEqual(0f, MapFog.ExploredFraction(m));
        MapFog.Reveal(m, new Vector3(15, 0, 15));
        Assert.IsTrue(MapFog.IsRevealed(m, new Vector3(15, 0, 15)));
        Assert.IsTrue(MapFog.IsRevealed(m, new Vector3(19, 0, 15)));
        Assert.IsFalse(MapFog.IsRevealed(m, new Vector3(28, 0, 28)));
        var exp = MapFog.Export();
        MapFog.Clear();
        MapFog.Import(exp);
        Assert.IsTrue(MapFog.IsRevealed(m, new Vector3(15, 0, 15)));
        MapFog.Import(new List<SceneFog> { new SceneFog { scene = "Bad", width = 4, height = 4, bits = "%%%" } });   // never throws
    }

    [Test]
    public void TwelveMarblesTwoPerWingWithUniqueNumbers()
    {
        var numbers = new List<int>();
        foreach (var s in Wings.Skip(1))
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene($"Assets/Scenes/{s}.unity");
            var here = Object.FindObjectsByType<MarbleCollectible>(FindObjectsSortMode.None);
            Assert.AreEqual(2, here.Length, "marbles in " + s);
            numbers.AddRange(here.Select(m => m.number));
            foreach (var mb in here)
            {
                Assert.IsNotNull(mb.GetComponent<Collider>(), "collider so E can reach it");
                var map = MapLibrary.Get(s);
                Assert.IsTrue(map.Contains(mb.transform.position), "marble " + mb.number + " is inside the map");
            }
        }
        CollectionAssert.AreEquivalent(Enumerable.Range(1, Marbles.Total), numbers);
    }

    [Test]
    public void MarbleIdsAndCount()
    {
        Assert.AreEqual("marble_01", Marbles.Id(1));
        Assert.AreEqual("marble_12", Marbles.Id(12));
        var w = new WorldState(); w.flags.Add("marble_05"); w.flags.Add("marble_09"); w.flags.Add("not_a_marble");
        Assert.AreEqual(2, Marbles.Found(w));
    }
}

public class SettingsTests
{
    static readonly string[] Keys = { "SZ_Gfx", "SZ_Sens", "SZ_InvertY", "SZ_Fov", "SZ_Bright", "SZ_SubSize", "SZ_Hints", "SZ_Cross", "SZ_ObjHud" };
    Dictionary<string, int> saved;

    [SetUp] public void SetUp() { saved = Keys.Where(PlayerPrefs.HasKey).ToDictionary(k => k, PlayerPrefs.GetInt); foreach (var k in Keys) PlayerPrefs.DeleteKey(k); }
    [TearDown] public void TearDown() { foreach (var k in Keys) PlayerPrefs.DeleteKey(k); foreach (var kv in saved) PlayerPrefs.SetInt(kv.Key, kv.Value); }

    [Test]
    public void DefaultsMatchTheOriginalFeel()
    {
        Assert.AreEqual(0.15f, SubjectZeroSettings.LookDegreesPerPixel, 0.01f, "default sensitivity is the old 0.15 deg/px");
        Assert.AreEqual(75, SubjectZeroSettings.FieldOfView, "the Player camera's field of view");
        Assert.AreEqual(0f, SubjectZeroSettings.ExposureOffset);
        Assert.IsTrue(SubjectZeroSettings.Hints && SubjectZeroSettings.Crosshair && !SubjectZeroSettings.InvertY);
    }

    [Test]
    public void ValuesAreClamped()
    {
        SubjectZeroSettings.Sensitivity = 500; Assert.AreEqual(100, SubjectZeroSettings.Sensitivity);
        SubjectZeroSettings.FieldOfView = 10; Assert.AreEqual(60, SubjectZeroSettings.FieldOfView);
        SubjectZeroSettings.Brightness = -5; Assert.AreEqual(0, SubjectZeroSettings.Brightness);
        Assert.Less(SubjectZeroSettings.ExposureOffset, 0f);
        SubjectZeroSettings.SubtitleSize = 9; Assert.AreEqual(1.3f, SubjectZeroSettings.SubtitleScale);
    }

    [Test]
    public void GraphicsPresetsAreThreeDifferentLevels()
    {
        Assert.AreEqual(2, SubjectZeroSettings.Graphics, "High by default");
        var levels = new[] { 0, 1, 2 }.Select(SubjectZeroSettings.QualityIndexFor).ToArray();
        foreach (var l in levels) Assert.GreaterOrEqual(l, 0, "every preset has its Quality level");
        Assert.AreEqual(3, levels.Distinct().Count(), "Low, Medium and High are different levels");
        var assets = levels.Select(l => QualitySettings.GetRenderPipelineAssetAt(l)).ToArray();
        Assert.AreEqual(3, assets.Distinct().Count(), "each uses its own URP asset");
        var med = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)assets[1];
        var high = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)assets[2];
        var low = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)assets[0];
        Assert.Less(med.mainLightShadowmapResolution, high.mainLightShadowmapResolution);
        Assert.Greater(med.mainLightShadowmapResolution, low.mainLightShadowmapResolution);
        Assert.IsTrue(med.supportsAdditionalLightShadows, "Medium keeps flashlight and lamp shadows");
        int before = QualitySettings.GetQualityLevel();
        foreach (var p in new[] { 0, 1, 2 })
        {
            SubjectZeroSettings.Graphics = p;
            Assert.AreEqual(levels[p], QualitySettings.GetQualityLevel());
        }
        QualitySettings.SetQualityLevel(before, true);
    }
}
