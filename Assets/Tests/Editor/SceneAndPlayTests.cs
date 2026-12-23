using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SubjectZero.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Every game scene opens cleanly and has what the systems rely on.</summary>
public class SceneSmokeTests
{
    static readonly string[] Wings = { "Level_Demo", "Ward", "Staff", "Doctor", "Basement", "Treatment", "Procedure" };

    static string[] BuildScenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => Path.GetFileNameWithoutExtension(s.path)).ToArray();

    [Test]
    public void AllGameScenesAreInTheBuild()
    {
        foreach (var s in Wings.Concat(new[] { "MainMenu" })) CollectionAssert.Contains(BuildScenes, s);
        Assert.AreEqual("MainMenu", BuildScenes[0], "the main menu must be scene 0");
    }

    [Test, TestCaseSource(nameof(Wings))]
    public void SceneIsPlayable(string scene)
    {
        EditorSceneManager.OpenScene($"Assets/Scenes/{scene}.unity");
        Assert.IsNotNull(Object.FindFirstObjectByType<PlayerMove>(), "player");
        Assert.IsNotNull(Object.FindFirstObjectByType<FlashlightController>(), "flashlight controller");
        Assert.IsNotNull(Object.FindFirstObjectByType<Interactor>(), "interactor");
        int missing = 0;
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
        Assert.AreEqual(0, missing, "missing scripts");
        foreach (var ex in Object.FindObjectsByType<SceneExit>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            CollectionAssert.Contains(BuildScenes, ex.sceneName, ex.name + " leads to a scene in the build");
        Assert.IsNull(GameObject.Find("GameSystems"), "GameSystems is made at runtime; a copy in the scene would make two");
    }

    [Test]
    public void ExitsArriveAtRealSpawnPoints()
    {
        var spawns = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.HashSet<string>>();
        var exits = new System.Collections.Generic.List<(string from, string to, string id)>();
        foreach (var s in Wings)
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/{s}.unity");
            spawns[s] = new System.Collections.Generic.HashSet<string>(Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(p => p.id));
            foreach (var e in Object.FindObjectsByType<SceneExit>(FindObjectsInactive.Include, FindObjectsSortMode.None)) exits.Add((s, e.sceneName, e.spawnId));
        }
        foreach (var e in exits.Where(x => spawns.ContainsKey(x.to) && !string.IsNullOrEmpty(x.id)))
            Assert.IsTrue(spawns[e.to].Contains(e.id), $"{e.from} -> {e.to}: spawn '{e.id}' exists");
    }

    [Test]
    public void ObjectiveMarkersPointAtRealObjects()
    {
        var names = new System.Collections.Generic.HashSet<string>();
        foreach (var s in Wings)
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/{s}.unity");
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) names.Add(t.name);
        }
        var missing = Objectives.All.Where(o => o.markers.Length > 0 && !o.markers.Any(names.Contains)).Select(o => o.id).ToList();
        Assert.IsEmpty(missing, "objectives whose map marker object is in no scene: " + string.Join(", ", missing));
    }

    [Test]
    public void UIAnimationsAndArtExist()
    {
        foreach (var c in new[] { "SZToast", "SZBanner", "SZFadeIn" })
            Assert.IsNotNull(Resources.Load<RuntimeAnimatorController>("SZ/Anim/" + c), c);
        Assert.IsNotNull(Resources.Load<Sprite>("SZ/UI/MenuBackground"));
        Assert.IsNotNull(Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF"));
        foreach (var c in Marbles.Colours)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Collectibles/Marble_{char.ToUpper(c[0]) + c.Substring(1)}.prefab");
            Assert.IsNotNull(p, c);
            Assert.IsNotNull(p.GetComponent<MarbleCollectible>());
            Assert.IsNotNull(p.GetComponent<Animator>().runtimeAnimatorController, "glint clip");
        }
    }
}

/// <summary>
/// Plays the game for real (enters Play Mode): the menu, a wing, the journal, pause, saving, loading and a pickup.
/// </summary>
public class PlayModeFlowTests
{
    string dir;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        dir = Path.Combine(Path.GetTempPath(), "SZPlay_" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        SaveSystem.RootOverride = dir;
        Profile.RootOverride = dir;
        System.Environment.SetEnvironmentVariable("SZ_TEST_DATA", dir);   // statics reset when Play Mode reloads scripts
        Profile.Unload();
        yield return new EnterPlayMode();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return new ExitPlayMode();
        System.Environment.SetEnvironmentVariable("SZ_TEST_DATA", null);
        SaveSystem.RootOverride = null;
        Profile.RootOverride = null;
        Profile.Unload();
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
    }

    static IEnumerator Load(string scene)
    {
        SceneManager.LoadScene(scene);
        for (int i = 0; i < 10; i++) yield return null;
    }

    [UnityTest]
    public IEnumerator TestsNeverTouchRealSaves()
    {
        yield return null;
        Assert.IsFalse(Path.GetFullPath(SaveSystem.PathFor("auto")).StartsWith(Path.GetFullPath(Application.persistentDataPath)), "saves go to the test folder");
    }

    [UnityTest]
    public IEnumerator MainMenuGetsLoadGameAndExtras()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("MainMenu");
        Assert.IsNotNull(GameObject.Find("LoadGameButton"), "Load Game button");
        Assert.IsNotNull(GameObject.Find("ExtrasButton"), "Extras button");
        Assert.IsNotNull(SZRuntime.Instance, "systems started");
    }

    [UnityTest]
    public IEnumerator WingRunsHudJournalAndPause()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Ward");
        yield return new WaitForSeconds(1f);
        Assert.IsTrue(GameSession.InGameplay);
        Assert.IsTrue(StoryFlag.IsSet("visited_Ward"), "visiting is recorded");
        Assert.IsNotNull(ObjectiveTracker.Instance.Current, "an objective is shown");
        Assert.IsTrue(Objectives.CurrentIndex(WorldState.Capture()) >= Objectives.All.FindIndex(o => o.id == "ward_out"));

        // journal: every tab builds, the game pauses while it is open
        foreach (GameMenu.Tab tab in System.Enum.GetValues(typeof(GameMenu.Tab)))
        {
            GameMenu.Instance.Open(tab);
            yield return null;
            Assert.IsTrue(GameMenu.Instance.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(PlayerState.UIOpen);
        }
        GameMenu.Instance.Close();
        yield return null;
        Assert.AreEqual(1f, Time.timeScale);

        // pause menu
        Assert.IsNotNull(PauseMenu.Instance);
        PauseMenu.Instance.Pause();
        yield return null;
        Assert.IsTrue(PauseMenu.Instance.IsPaused);
        Assert.AreEqual(0f, Time.timeScale);
        PauseMenu.Instance.Resume();
        yield return null;
        Assert.AreEqual(1f, Time.timeScale);

        // the map has explored the area around the player
        var map = MapLibrary.Get("Ward");
        var p = Object.FindFirstObjectByType<PlayerMove>().transform.position;
        Assert.IsTrue(MapFog.IsRevealed(map, p));
    }

    [UnityTest]
    public IEnumerator SaveAndLoadPutThePlayerBack()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Staff");
        yield return new WaitForSeconds(0.5f);
        var player = Object.FindFirstObjectByType<PlayerMove>();
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.transform.position += new Vector3(0.5f, 0, 1.5f);
        if (cc != null) cc.enabled = true;
        var saved = player.transform.position;
        GameState.Instance.MarkCollected("test_flag");
        Assert.IsTrue(SaveSystem.SaveTo("slot2", "test"));
        Assert.IsTrue(File.Exists(SaveSystem.ThumbFor("slot2")), "thumbnail written");

        GameState.Instance.collected.Remove("test_flag");
        yield return Load("Ward");
        Assert.IsTrue(SaveSystem.Load("slot2"));
        float until = Time.realtimeSinceStartup + 15f;
        while (Time.realtimeSinceStartup < until && SceneManager.GetActiveScene().name != "Staff") yield return null;
        yield return new WaitForSecondsRealtime(2.5f);
        Assert.AreEqual("Staff", SceneManager.GetActiveScene().name);
        Assert.IsTrue(StoryFlag.IsSet("test_flag"), "flags restored");
        var back = Object.FindFirstObjectByType<PlayerMove>().transform.position;
        Assert.Less(Vector3.Distance(saved, back), 0.3f, "player is where they saved");
        // the slot loaded, or the autosave if a checkpoint at that spot saved again straight after loading
        CollectionAssert.Contains(new[] { "slot2", "auto" }, SaveSystem.SessionSlot);
    }

    [UnityTest]
    public IEnumerator TakingAMarbleCountsAndRemembersIt()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Basement");
        var m = Object.FindObjectsByType<MarbleCollectible>(FindObjectsSortMode.None).OrderBy(x => x.number).First();
        int n = m.number;
        int before = Marbles.Found(WorldState.Capture());
        m.Interact(Object.FindFirstObjectByType<Interactor>());
        Assert.IsFalse(m.gameObject.activeSelf);
        Assert.AreEqual(before + 1, Marbles.Found(WorldState.Capture()));
        Assert.Contains(Marbles.Id(n), Profile.Data.marbles);
        yield return null;
        yield return null;
        Assert.IsTrue(Trophies.Has("lost_and_found"), "first marble trophy");
        yield return Load("Basement");
        var again = Object.FindObjectsByType<MarbleCollectible>(FindObjectsSortMode.None).FirstOrDefault(x => x.number == n);
        Assert.IsNull(again, "a taken marble does not come back");
    }

    [UnityTest]
    public IEnumerator NewGamePlaysTheOpeningEvenWhenOldSavesExist()
    {
        LogAssert.ignoreFailingMessages = true;
        // a save from another playthrough is on disk
        Directory.CreateDirectory(Path.GetDirectoryName(SaveSystem.PathFor("slot1")));
        File.WriteAllText(SaveSystem.PathFor("slot1"), JsonUtility.ToJson(new SaveData { sceneName = "Ward", savedAt = "2026-12-01T10:00:00Z" }));
        Assert.IsTrue(SaveSystem.Exists());
        SaveSystem.NewGame();
        yield return Load("Level_Demo");
        var op = Object.FindFirstObjectByType<OpeningSequence>();
        Assert.IsNotNull(op);
        Assert.IsTrue(op.enabled, "the wake-up plays on a new game");

        // once this run has a save, reloading the Hub skips it
        Assert.IsTrue(SaveSystem.SaveTo("slot2", "test"));
        yield return Load("Level_Demo");
        Assert.IsFalse(Object.FindFirstObjectByType<OpeningSequence>().enabled, "no wake-up after the run has saved");
    }

    static IEnumerator Wait(float seconds)
    {
        float until = Time.time + seconds;
        while (Time.time < until) yield return null;
    }

    [UnityTest]
    public IEnumerator FuseRaisesCorruptionALittleAndTheSaveKeepsIt()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Level_Demo");
        var cm = CorruptionManager.Instance;
        cm.SetValue(15f);
        GameState.Instance.TakeFuse();
        Object.FindFirstObjectByType<FuseBox>().Interact(null);
        yield return Wait(10f);
        Assert.AreEqual(25f, cm.value, 0.01f, "the fuse adds 10");
        Assert.Less(cm.corruptionVolume.weight, 0.2f, "the look is still mild at 25");
        Assert.AreEqual(25f, SaveSystem.Read("auto").corruption, 0.01f, "the checkpoint after the fuse remembers the raise");
    }

    [UnityTest]
    public IEnumerator RecordsCabinetsOpenAndCloseAndR14HoldsTheForm()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Level_Demo");
        var parts = GameObject.Find("Record cabinets").GetComponentsInChildren<Door>();
        Assert.Greater(parts.Length, 60, "drawers and doors");
        foreach (var d in parts)
        {
            d.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;     // no camera is looking in a test
            var c = d.GetComponent<Collider>().bounds.center;
            Assert.IsTrue(Physics.Raycast(c + d.transform.parent.forward, -d.transform.parent.forward, out var hit, 1.5f, ~0, QueryTriggerInteraction.Ignore));
            Assert.AreEqual(d, hit.collider.GetComponentInParent<Door>(), d.transform.parent.name + "/" + d.name + " can be reached");
        }
        var shut = parts.Select(d => (d.transform.localPosition, d.transform.localRotation)).ToArray();
        foreach (var d in parts) d.Interact(null);
        yield return Wait(1.5f);
        for (int i = 0; i < parts.Length; i++)
            Assert.IsTrue(Vector3.Distance(shut[i].localPosition, parts[i].transform.localPosition) > 0.3f || Quaternion.Angle(shut[i].localRotation, parts[i].transform.localRotation) > 90f, parts[i].name + " opened");
        foreach (var d in parts) if (d.name != "Drawer_3") d.Interact(null);
        yield return Wait(1.5f);
        for (int i = 0; i < parts.Length; i++)
            if (parts[i].name != "Drawer_3") Assert.IsTrue(Vector3.Distance(shut[i].localPosition, parts[i].transform.localPosition) < 0.01f && Quaternion.Angle(shut[i].localRotation, parts[i].transform.localRotation) < 1f, parts[i].name + " closed");
        var form = GameObject.Find("Doc_R14").GetComponent<Collider>().bounds.center;
        var eye = new Vector3(15f, 1.65f, -42.1f);
        Physics.SyncTransforms();
        Assert.IsTrue(Physics.Raycast(eye, form - eye, out var h, 2f, ~0, QueryTriggerInteraction.Ignore));
        Assert.AreEqual("Doc_R14", h.collider.name, "the consent form can be read from the open R-14 drawer");
    }

    [UnityTest]
    public IEnumerator QuicksaveHasItsOwnSlot()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Ward");
        yield return new WaitForSecondsRealtime(0.5f);
        Assert.IsTrue(SaveSystem.SaveTo(SaveSystem.Quick, "quicksave"));
        var info = SaveSystem.List().First(x => x.slot == SaveSystem.Quick);
        Assert.IsTrue(info.exists && !info.damaged);
        Assert.AreEqual("QUICKSAVE", info.Title);
        Assert.AreEqual(SaveSystem.Quick, SaveSystem.Newest());

        // the Save Game screen offers only the three manual slots; the Load screen lists all five
        var root = SZUI.MakeCanvas("TestCanvas", 10).transform;
        var save = SlotScreen.Build(root, SlotScreen.Mode.Save, () => { });
        yield return null;
        Assert.AreEqual(3, save.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Slot_")));
        Object.Destroy(save.gameObject);
        var load = SlotScreen.Build(root, SlotScreen.Mode.Load, () => { });
        yield return null;
        Assert.AreEqual(5, load.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Slot_")));
        Object.Destroy(root.gameObject);

        Assert.IsTrue(SaveSystem.Load(SaveSystem.Quick));
        yield return new WaitForSecondsRealtime(3f);
        Assert.AreEqual("Ward", SceneManager.GetActiveScene().name);
    }

    [UnityTest]
    public IEnumerator ArrivingShowsTheLocationCard()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Staff");
        yield return new WaitForSecondsRealtime(2.2f);
        var card = GameObject.Find("Location");
        Assert.IsNotNull(card);
        var name = card.transform.Find("Name").GetComponent<TMPro.TMP_Text>().text;
        Assert.AreEqual("STAFF WING", name);
        Assert.Greater(card.GetComponent<CanvasGroup>().alpha, 0.5f, "the card is showing");
    }

    // ---- phase 9: batteries can be picked up, the Ward C shutter is raised and walked under with no fade ----

    static void SkipWakeUp()
    {
        var os = Object.FindFirstObjectByType<OpeningSequence>();
        if (os != null)
        {
            var a = os.GetComponent<Animator>(); if (a != null) a.enabled = false;
            os.transform.localPosition = Vector3.zero; os.transform.localRotation = Quaternion.identity; os.enabled = false;
        }
        var look = Object.FindFirstObjectByType<PlayerLook>(); if (look != null) look.lookEnabled = true;
        var move = Object.FindFirstObjectByType<PlayerMove>(); if (move != null) move.moveEnabled = true;
        var it = Object.FindFirstObjectByType<Interactor>(); if (it != null) it.enabled = true;
        var warden = GameObject.Find("Warden"); if (warden != null) warden.SetActive(false);   // no catch in the middle of a test
    }

    static void Place(Vector3 pos, float yaw, float pitch)
    {
        var p = Object.FindFirstObjectByType<PlayerMove>(); var cc = p.GetComponent<CharacterController>();
        cc.enabled = false; p.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f)); cc.enabled = true;
        Object.FindFirstObjectByType<PlayerLook>().Pitch = pitch;
        Physics.SyncTransforms();
    }

    [UnityTest]
    public IEnumerator LookingAtABatteryOffersItAndETakesIt()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Level_Demo");
        SkipWakeUp();
        var bat = Object.FindObjectsByType<BatteryPickup>(FindObjectsSortMode.None).First(b => b.name.Contains("records-hall"));
        var fl = Object.FindFirstObjectByType<FlashlightController>(); fl.Restore(true, 0.5f, 0);
        var b0 = bat.transform.position;
        Place(new Vector3(b0.x, 0f, b0.z + 1.0f), 180f, 0f);
        yield return null;
        var it = Object.FindFirstObjectByType<Interactor>();
        var eye = it.cam.transform.position; var d = b0 - eye;
        Object.FindFirstObjectByType<PlayerLook>().Pitch = Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;   // look straight at it
        for (int i = 0; i < 3; i++) yield return null;
        var hits = Physics.RaycastAll(it.cam.transform.position, it.cam.transform.forward, it.reach, it.hitMask, QueryTriggerInteraction.Collide).OrderBy(h => h.distance);
        string seen = string.Join(", ", hits.Select(h => h.collider.name + (h.collider.isTrigger ? "(trigger)" : "") + "@" + h.distance.ToString("F2")));
        Assert.IsInstanceOf<BatteryPickup>(it.Current, "the battery in the Records corridor shows its prompt; eye " + eye.ToString("F2") + " battery " + b0.ToString("F2") + " ray hits: " + seen);
        it.Current.Interact(it);
        Assert.AreEqual(1, fl.Batteries, "E takes it");
        Assert.IsFalse(bat.gameObject.activeSelf, "and it is gone from the floor");
    }

    [UnityTest]
    public IEnumerator WardShutterRaisesAndWalkingUnderItEntersWardWithoutAFade()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Level_Demo");
        SkipWakeUp();
        var gate = Object.FindFirstObjectByType<ShutterGate>();
        Assert.IsNotNull(gate, "the Ward shutter has its gate");
        Assert.IsTrue(gate.locked, "chained at first");
        StringAssert.StartsWith("Chained shut", gate.Prompt);
        GameState.Instance.TakeFuse();
        Object.FindFirstObjectByType<FuseBox>().Interact(null);                 // the power comes back...
        yield return Wait(10f);
        Assert.IsFalse(gate.locked, "...and that unlocks the shutter");
        Assert.AreEqual("Raise the shutter", gate.Prompt);
        gate.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
        gate.Interact(null);
        yield return Wait(2.8f);
        Assert.IsFalse(gate.GetComponent<MeshCollider>().enabled, "the panel no longer blocks the way");
        Assert.IsTrue(gate.transform.Find("Ward crossing").GetComponent<BoxCollider>().enabled, "the crossing is live");
        // walk under it
        Place(new Vector3(0.2f, 0f, -34.0f), 180f, 5f);
        var cc = Object.FindFirstObjectByType<PlayerMove>().GetComponent<CharacterController>();
        float until = Time.time + 4f;
        while (SceneManager.GetActiveScene().name != "Ward" && Time.time < until) { if (cc != null && cc.enabled) cc.Move(Vector3.back * 1.6f * Time.deltaTime + Vector3.down * 0.05f); yield return null; }
        until = Time.time + 25f;
        while (SceneManager.GetActiveScene().name != "Ward" && Time.time < until) yield return null;
        Assert.AreEqual("Ward", SceneManager.GetActiveScene().name, "walking under the shutter goes on into Ward C");
        for (int i = 0; i < 4; i++) yield return null;
        var p = Object.FindFirstObjectByType<PlayerMove>().transform;
        Assert.That(p.position.z, Is.InRange(0.55f, 1.6f), "arrives just inside the Ward shutter");
        Assert.That(Mathf.Abs(p.position.x), Is.LessThan(0.6f));
        Assert.That(Mathf.Abs(Mathf.DeltaAngle(p.eulerAngles.y, 0f)), Is.LessThan(10f), "still facing forward");
        Assert.Less(ScreenFader.Instance.fadeImage.color.a, 0.05f, "no fade to black");
        var inside = GameObject.Find("Props/Ward shutter (inside)").GetComponent<Animator>();
        inside.cullingMode = AnimatorCullingMode.AlwaysAnimate; yield return null;
        Assert.IsTrue(inside.GetCurrentAnimatorStateInfo(0).IsName("Slam") || inside.GetNextAnimatorStateInfo(0).IsName("Slam"), "the inside shutter crashes down behind");
    }

    [UnityTest]
    public IEnumerator EchoNeverAppearsInFrontOfThePlayer()
    {
        LogAssert.ignoreFailingMessages = true;
        int was = SubjectZeroSettings.Difficulty;
        SubjectZeroSettings.Difficulty = (int)DifficultyLevel.Hard;
        try
        {
            yield return Load("Ward");
            SkipWakeUp();
            var echo = Object.FindFirstObjectByType<EchoAI>();
            var fig = echo.figure;
            var door = GameObject.Find("Props/Door_NursesStation").GetComponentInChildren<Door>(); if (door != null) door.Open();
            Place(new Vector3(-6.4f, 0f, 6.3f), 270f, 0f);                    // at the key cabinet, facing it
            yield return Wait(0.6f);
            echo.Begin();                                                     // the keyring is taken
            var cc = Object.FindFirstObjectByType<PlayerMove>().GetComponent<CharacterController>();
            // walk the route out (slid along it, so furniture cannot stop the test): to the door, then into the corridor
            var route = new[] { new Vector3(-6.4f, 0f, 6.3f), new Vector3(-4.0f, 0f, 7.0f), new Vector3(-2.0f, 0f, 7.0f), new Vector3(0f, 0f, 7.0f), new Vector3(0f, 0f, 11f) };
            int leg = 1; Vector3 at = route[0];
            System.Func<float, bool, bool> step = (dt, watchBack) =>
            {
                if (leg >= route.Length) return false;
                at = Vector3.MoveTowards(at, route[leg], 1.4f * dt); if (Vector3.Distance(at, route[leg]) < 0.01f) leg++;
                float yaw = watchBack ? 270f : Quaternion.LookRotation((leg < route.Length ? route[leg] : at + Vector3.forward) - at + new Vector3(0.0001f, 0f, 0f)).eulerAngles.y;
                Place(at, yaw, 0f); return true;
            };
            // first two legs walking backwards, still watching the cabinet: she must not pop in where the player looks
            while (leg <= 2) { step(Time.deltaTime, true); yield return null; Assert.IsFalse(fig.activeSelf, "she does not appear in front of the player"); }
            // then face the way out and keep going: now she can step onto the trail behind
            float until = Time.time + 5f;
            while (Time.time < until && !fig.activeSelf) { step(Time.deltaTime, false); yield return null; }
            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            string state = "mode " + typeof(EchoAI).GetField("mode", bf)?.GetValue(echo) + ", player " + cc.transform.position.ToString("F2");
            Assert.IsTrue(fig.activeSelf, "she appears once the player has turned away; " + state);
            var cam = PlayerCamera.Get(); var vp = cam.WorldToViewportPoint(echo.transform.position + Vector3.up * 1.2f);
            Assert.IsTrue(vp.z < 0f || vp.x < 0f || vp.x > 1f, "and she appeared behind, not on screen");
        }
        finally { SubjectZeroSettings.Difficulty = was; }
    }

    [UnityTest]
    public IEnumerator TreatmentLetterCanBeReachedAndRead()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Treatment");
        var col = GameObject.Find("Props/Pinned letter (A3-3)").GetComponentInChildren<Collider>();
        var c = col.bounds.center; var foot = new Vector3(c.x + 0.9f, 0f, c.z);
        Physics.SyncTransforms();
        Assert.IsFalse(Physics.CheckCapsule(foot + Vector3.up * 0.32f, foot + Vector3.up * 1.48f, 0.3f, ~0, QueryTriggerInteraction.Ignore), "there is room to stand in front of the letter");
        var eye = foot + Vector3.up * 1.6f;
        Assert.IsTrue(Physics.Raycast(eye, (c - eye).normalized, out var h, 2f, ~0, QueryTriggerInteraction.Ignore) && h.collider == col, "E reaches the letter from there");
    }

    [UnityTest]
    public IEnumerator TheOtherKneelsOnTheFloorAndIsSolid()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Procedure");
        var other = Object.FindFirstObjectByType<OtherAI>(FindObjectsInactive.Include);
        other.gameObject.SetActive(true); other.enabled = false;
        var nav = other.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (nav) nav.enabled = false;
        var an = other.transform.Find("Body/Model").GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        yield return Wait(1.5f);
        float floorY = other.transform.position.y, lowest = 99f;
        foreach (var r in other.GetComponentsInChildren<SkinnedMeshRenderer>()) { var m = new Mesh(); r.BakeMesh(m); foreach (var v in m.vertices) lowest = Mathf.Min(lowest, r.transform.TransformPoint(v).y); }
        Assert.That(lowest - floorY, Is.InRange(-0.05f, 0.08f), "kneeling on the floor, not sunk into it");
        var cap = other.GetComponent<CapsuleCollider>();
        Assert.IsNotNull(cap); Assert.IsTrue(cap.enabled && !cap.isTrigger, "the player cannot walk through The Other");
    }

    [UnityTest]
    public IEnumerator EndingChoicesShowAPopupWhenTheyUnlock()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Procedure");
        var ec = Object.FindFirstObjectByType<EndingController>(FindObjectsInactive.Include);
        Assert.IsNotNull(ec.GetComponent<EndingChoicePopup>(), "the popup sits next to the endings");
        yield return null;
        Assert.IsNull(GameObject.Find("Ending choice"), "nothing before the confrontation ends");
        foreach (var c in ec.choices) c.Unlock();
        for (int i = 0; i < 3; i++) yield return null;
        var canvas = GameObject.Find("Ending choice");
        Assert.IsNotNull(canvas, "the choice popup opens");
        var labels = canvas.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text).ToList();
        foreach (var c in ec.choices) CollectionAssert.Contains(labels, c.label, "it lists " + c.label);
        Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "the mouse is free to click");
    }

    [UnityTest]
    public IEnumerator FuseBringsTheWardenWhoOpensTheRecordsDoor()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Level_Demo");
        var os = Object.FindFirstObjectByType<OpeningSequence>();
        if (os != null) { var a = os.GetComponent<Animator>(); if (a) a.enabled = false; os.transform.localRotation = Quaternion.identity; os.enabled = false; }
        var warden = Object.FindFirstObjectByType<WardenAI>();
        Assert.IsNotNull(warden.GetComponent<WardenDoors>(), "the Warden can open doors");
        warden.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var door = GameObject.Find("Props/Door pivot (Records_Door_Hinge)/Records_Door_Hinge").GetComponent<Door>();
        door.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        door.Unlock(); door.Close();
        var box = GameObject.Find("Props/Fuse box");
        Place(new Vector3(11.9f, 0f, -45.5f), 270f, 0f);                                                    // the player stands at the fuse box
        PlayerState.IsHidden = true;                                                                             // keep the test about the door, not the catch
        GameState.Instance.TakeFuse();
        Object.FindFirstObjectByType<FuseBox>().Interact(null);
        float until = Time.time + 60f;
        while (!door.IsOpen && Time.time < until) yield return null;
        PlayerState.IsHidden = false;
        var agent = warden.GetComponent<UnityEngine.AI.NavMeshAgent>();
        Assert.IsTrue(door.IsOpen, "the Warden opened the Records door on his way to the fuse box; he got to " + warden.transform.position.ToString("F1") + " path " + agent.pathStatus);
    }

    static float Lowest(Transform model)
    {
        float low = 99f;
        foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()) { var m = new Mesh(); r.BakeMesh(m); foreach (var v in m.vertices) low = Mathf.Min(low, r.transform.TransformPoint(v).y); }
        return low;
    }

    [UnityTest]
    public IEnumerator NewBodiesRestOnTheFloorOrTable()
    {
        LogAssert.ignoreFailingMessages = true;
        // the Echo (Ward C): standing, then sitting on the floor
        yield return Load("Ward");
        var echo = Object.FindFirstObjectByType<EchoAI>(FindObjectsInactive.Include);
        echo.enabled = false; echo.figure.SetActive(true);
        var ea = echo.animator; ea.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        yield return Wait(1.0f);
        float floorY = echo.transform.position.y;
        Assert.That(Lowest(ea.transform) - floorY, Is.InRange(-0.06f, 0.08f), "the Echo stands on the floor");
        ea.SetTrigger("Sit"); yield return Wait(2.0f);
        Assert.That(Lowest(ea.transform) - floorY, Is.InRange(-0.08f, 0.1f), "and sits on it, not in it");
        // the Listener (Basement)
        yield return Load("Basement");
        var lis = Object.FindFirstObjectByType<ListenerAI>(FindObjectsInactive.Include);
        lis.gameObject.SetActive(true); lis.enabled = false;
        var nav = lis.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (nav) nav.enabled = false;
        lis.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        yield return Wait(1.0f);
        Assert.That(Lowest(lis.animator.transform) - lis.transform.position.y, Is.InRange(-0.06f, 0.08f), "the Listener stands on the floor");
        // Callum on the procedure table in the CCTV footage
        yield return Load("Treatment");
        var set = GameObject.Find("Gameplay/CCTV footage set (hidden below)"); set.SetActive(true);
        var model = set.transform.Find("Callum/Model"); model.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
        yield return Wait(1.0f);
        Assert.That(Lowest(model), Is.InRange(-39.14f, -39.04f), "Callum lies on the table top");
    }

    [UnityTest]
    public IEnumerator ScalpelWakeUpSwingGrabCutAndFall()
    {
        LogAssert.ignoreFailingMessages = true;
        SaveSystem.NewGame();                       // earlier tests may have left story flags (woke_free) behind
        yield return Load("Level_Demo");
        var w = GameObject.Find("Warden"); if (w) w.SetActive(false);
        var os = Object.FindFirstObjectByType<OpeningSequence>();
        Assert.IsNotNull(os.armsAnimator, "the wake-up has its patient arms");
        var scalpelOnTray = GameObject.Find("Wake-up props/Scalpel");
        Assert.IsTrue(scalpelOnTray.activeInHierarchy, "the scalpel lies on the tray");
        yield return Wait(3.0f);
        // the chain, the strap and the patient's legs hang in the room, seen by looking up past the feet
        Assert.IsNotNull(os.hangRig, "the hang rig is wired");
        var torn = os.hangRig.GetComponentsInChildren<Transform>(true).First(t => t.name == "StrapTorn").gameObject;
        var whole = os.hangRig.GetComponentsInChildren<Transform>(true).First(t => t.name == "StrapWhole").gameObject;
        Assert.IsTrue(whole.activeInHierarchy && !torn.activeInHierarchy, "the strap is whole round the ankles while hanging");
        var look = Object.FindFirstObjectByType<PlayerLook>();
        Assert.IsTrue(look.Hanging && look.lookEnabled, "the head can turn while hanging");
        Shot("wake_ahead"); look.Pitch = -70f; yield return null; Shot("wake_lookup"); look.Pitch = 0f;
        int side = 1; float until = Time.time + 12f; bool reached = false;
        System.Func<bool> inReach = () => os.armsAnimator.GetCurrentAnimatorStateInfo(0).IsName("Reach") || os.armsAnimator.GetNextAnimatorStateInfo(0).IsName("Reach");
        while (!reached && Time.time < until)
        {
            os.SwingPress(side); side = -side;
            float next = Time.time + 0.45f; while (Time.time < next) { yield return null; if (inReach()) reached = true; }
        }
        Assert.IsTrue(reached, "pressing W in rhythm swings the player to the tray, and the hand reaches out at the top of the swing");
        os.TakeScalpel(); yield return Wait(0.8f);
        Assert.IsFalse(scalpelOnTray.activeInHierarchy, "the scalpel has left the tray");
        yield return Wait(1.2f);
        var close = os.strapAnimator.transform.Find("Close");
        Assert.IsTrue(close != null && close.gameObject.activeInHierarchy, "curled up, the hands hold the strap round the patient's own ankles");
        Shot("wake_cut_start");
        for (int i = 0; i < os.strokesToCut; i++) { os.Stroke(); yield return Wait(0.4f); if (i == 3) Shot("wake_cut_deep"); }
        yield return Wait(4.0f);
        Assert.IsTrue(os.WakeFinished, "the strap snaps, the player falls and gets up free");
        Assert.IsFalse(os.armsAnimator.GetComponentInChildren<SkinnedMeshRenderer>(true).gameObject.activeInHierarchy, "the wake-up arms are gone afterwards");
        Assert.IsFalse(os.strapAnimator.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy), "the cut strap is no longer stuck to the screen");
        Assert.IsTrue(torn.activeInHierarchy && !whole.activeInHierarchy, "the torn end stays on the chain");
        Assert.IsFalse(look.Hanging, "the head look is back to normal after the fall");
        look.Pitch = -60f; yield return null; Shot("wake_after_up"); look.Pitch = 0f;
    }

    [UnityTest]
    public IEnumerator NewGameShowsTheEvidenceTapeThenTheWakeUp()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("MainMenu");
        var mm = Object.FindFirstObjectByType<SubjectZeroMainMenu>();
        Assert.AreEqual("IntroTape", mm.newGameScene, "New Game opens the evidence tape first");
        yield return Load("IntroTape");
        var tape = Object.FindFirstObjectByType<IntroTapePlayer>();
        Assert.IsNotNull(tape, "the tape scene has its player");
        var vp = tape.GetComponent<UnityEngine.Video.VideoPlayer>();
        Assert.IsNotNull(vp.clip, "the tape is assigned");
        Assert.Greater(vp.clip.length, 30.0, "the whole tape is there");
        yield return Wait(1.0f);
        tape.Skip();
        float until = Time.realtimeSinceStartup + 10f;
        while (SceneManager.GetActiveScene().name != "Level_Demo" && Time.realtimeSinceStartup < until) yield return null;
        Assert.AreEqual("Level_Demo", SceneManager.GetActiveScene().name, "skipping the tape goes to the wake-up");
    }

    [UnityTest]
    public IEnumerator FlashlightOnlyWorksInHandAndHandsFree()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Level_Demo");
        var w = GameObject.Find("Warden"); if (w) w.SetActive(false);
        var os = Object.FindFirstObjectByType<OpeningSequence>(); if (os) os.enabled = false;
        var fl = Object.FindFirstObjectByType<FlashlightController>();
        Assert.IsNotNull(fl.view, "the flashlight hands are wired");
        fl.Restore(true, 50f, 1);
        HeldItem.Reset(); HeldItem.Selected = "flashlight"; HeldItem.EmptyHands = false;
        yield return Wait(1.0f);
        Assert.IsTrue(fl.InHand, "the flashlight is in hand");
        Assert.IsTrue(fl.view.GetCurrentAnimatorStateInfo(0).IsName("Hold"), "the hands raise the flashlight");
        Shot("torch_hold");
        fl.view.SetTrigger("Reload"); yield return Wait(0.8f); Shot("torch_reload_a"); yield return Wait(0.8f); Shot("torch_reload_b"); yield return Wait(1.2f);
        HeldItem.ToggleEmpty(); yield return Wait(0.8f);
        Assert.IsFalse(fl.InHand, "hands free: nothing in hand");
        Assert.IsFalse(fl.IsOn, "the light cannot be on when it is not in hand");
        Assert.IsTrue(fl.view.GetCurrentAnimatorStateInfo(0).IsName("Away"), "the hands go down");
        Assert.IsNull(HeldItem.Refresh(WorldState.Capture(), false), "the HUD shows nothing held");
        HeldItem.Cycle(WorldState.Capture(), 1);
        Assert.IsFalse(HeldItem.EmptyHands, "the wheel takes the item out again");
        HeldItem.Reset(); HeldItem.Selected = null;
    }

    static void Shot(string name)
    {
        var pl = Object.FindFirstObjectByType<PlayerLook>(); var cam = pl != null ? pl.GetComponentInChildren<Camera>() : Camera.main; if (cam == null) return;
        var rt = new RenderTexture(1280, 720, 24); var keep = cam.targetTexture; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "SZShots"));
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "SZShots", name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = keep; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
    }
}
