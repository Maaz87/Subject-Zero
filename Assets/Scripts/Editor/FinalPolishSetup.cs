#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only. Menu: Tools > Hollowmere > Apply Final Polish   (run with Level_Demo open, then Ctrl+S)
// Builds normal, visible Canvas / AudioSource / prefab objects and Inspector event rows. Nothing is hidden in code.
//  1. GameSystems prefab: FaderCanvas (black Image + card TMP) for ScreenFader, and the wake-up
//     "Hold [E]" prompt with a Filled bar on the HUD Canvas.
//  2. SettingsMenu scene: SettingsPanel on the Canvas, sliders' On Value Changed and the option buttons'
//     On Click wired to it (Master, Music, Graphics, Difficulty, Subtitles).
//  3. Level_Demo:
//     - Warden: On Beam Noticed / On Spotted / On Lost You > WardenVoice.SayRandom
//     - Hub knock (A1-7): AudioSource by the Treatment door, played once by Register > On First Read
//     - Hub dial tone: looping AudioSource on a desk phone on the reception desk
//     - Batteries: 4 BatteryPickup prefabs on the critical path (Hub, vestibule, Records hall, alcove desk)
//     - Art: reception desk, ledger, the three door leaves, door signs, a wall clock and a waiting bench from
//       Noor's kit; the greybox renderers they replace are switched off (colliders stay).
// Ctrl+Z undoes the Level_Demo part. Running it again does not duplicate anything.
public static class FinalPolishSetup
{
    const string PrefabPath = "Assets/Resources/GameSystems.prefab";
    const string SettingsScenePath = "Assets/Scenes/SettingsMenu.unity";
    const string Art = "Assets/Art/Prefabs/Single/";
    const string ArtAsm = "Assets/Art/Prefabs/Assemblies/";

    [MenuItem("Tools/Hollowmere/Apply Final Polish")]
    static void Run()
    {
        Scene level = SceneManager.GetActiveScene();
        if (level.name != "Level_Demo")
        {
            EditorUtility.DisplayDialog("Apply Final Polish", "Open Level_Demo first (it must be the active scene), then run this again.", "OK");
            return;
        }

        BuildCanvasParts();
        WireSettingsScene();

        Undo.SetCurrentGroupName("Apply Final Polish");
        int group = Undo.GetCurrentGroup();
        WireWarden();
        ArtSwaps();      // before HubSounds: the desk is measured before the phone sits on it
        HubSounds();
        PlaceBatteries();
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(level);
        Debug.Log("Apply Final Polish: done. Press Ctrl+S to keep the Level_Demo changes.");
    }

    // ------------------------------------------------------------------ 1. Canvas parts in GameSystems
    static void BuildCanvasParts()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            // Fader canvas
            ScreenFader fader = root.GetComponentInChildren<ScreenFader>(true);
            if (fader != null)
            {
                Transform old = root.transform.Find("FaderCanvas");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                GameObject canvasGo = NewCanvas(root.transform, "FaderCanvas", 100);
                GameObject img = UI(canvasGo.transform, "FadeImage", typeof(Image));
                Stretch((RectTransform)img.transform);
                Image fi = img.GetComponent<Image>();
                fi.color = new Color(0f, 0f, 0f, 1f);
                fi.raycastTarget = false;
                GameObject card = UI(canvasGo.transform, "CardText", typeof(TextMeshProUGUI));
                RectTransform crt = (RectTransform)card.transform;
                crt.anchorMin = new Vector2(0.1f, 0.3f); crt.anchorMax = new Vector2(0.9f, 0.7f);
                crt.offsetMin = crt.offsetMax = Vector2.zero;
                TextMeshProUGUI ct = card.GetComponent<TextMeshProUGUI>();
                ct.fontSize = 40; ct.alignment = TextAlignmentOptions.Center; ct.color = new Color(0.85f, 0.88f, 0.86f); ct.text = "";
                ct.raycastTarget = false;
                fader.fadeImage = fi;
                fader.cardText = ct;
            }
            else Debug.LogWarning("Apply Final Polish: no ScreenFader in GameSystems.");

            // Wake-up hold prompt on the HUD
            HUDPanel hud = root.GetComponentInChildren<HUDPanel>(true);
            Transform hudCanvas = root.transform.Find("HUDCanvas");
            if (hud != null && hudCanvas != null)
            {
                Transform old = hudCanvas.Find("HoldPrompt");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                GameObject grp = UI(hudCanvas, "HoldPrompt");
                RectTransform g = (RectTransform)grp.transform;
                g.anchorMin = new Vector2(0.35f, 0.16f); g.anchorMax = new Vector2(0.65f, 0.24f);
                g.offsetMin = g.offsetMax = Vector2.zero;

                GameObject label = UI(grp.transform, "Label", typeof(TextMeshProUGUI));
                RectTransform l = (RectTransform)label.transform;
                l.anchorMin = new Vector2(0f, 0.45f); l.anchorMax = Vector2.one; l.offsetMin = l.offsetMax = Vector2.zero;
                TextMeshProUGUI lt = label.GetComponent<TextMeshProUGUI>();
                lt.text = "Hold [E]"; lt.fontSize = 30; lt.alignment = TextAlignmentOptions.Center; lt.color = new Color(1f, 1f, 1f, 0.9f);

                GameObject bg = UI(grp.transform, "BarBack", typeof(Image));
                RectTransform b = (RectTransform)bg.transform;
                b.anchorMin = new Vector2(0.1f, 0.15f); b.anchorMax = new Vector2(0.9f, 0.3f); b.offsetMin = b.offsetMax = Vector2.zero;
                bg.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.2f);

                GameObject fill = UI(bg.transform, "BarFill", typeof(Image));
                Stretch((RectTransform)fill.transform);
                Image f = fill.GetComponent<Image>();
                f.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                f.color = new Color(0f, 1f, 0.82407f, 0.9f);
                f.type = Image.Type.Filled;
                f.fillMethod = Image.FillMethod.Horizontal;
                f.fillAmount = 0f;

                grp.SetActive(false);
                hud.holdPrompt = grp;
                hud.holdFill = f;
            }
            else Debug.LogWarning("Apply Final Polish: HUDCanvas not found. Run Build HUD first, then this again.");

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("Apply Final Polish: FaderCanvas and Hold [E] prompt built in GameSystems.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // ------------------------------------------------------------------ 2. Settings scene
    static void WireSettingsScene()
    {
        Scene s = SceneManager.GetSceneByPath(SettingsScenePath);
        bool opened = false;
        if (!s.isLoaded) { s = EditorSceneManager.OpenScene(SettingsScenePath, OpenSceneMode.Additive); opened = true; }

        Canvas canvas = null;
        foreach (GameObject go in s.GetRootGameObjects()) { canvas = go.GetComponentInChildren<Canvas>(true); if (canvas != null) break; }
        if (canvas == null) Debug.LogWarning("Apply Final Polish: no Canvas in SettingsMenu.");
        else
        {
            SettingsPanel panel = canvas.GetComponent<SettingsPanel>();
            if (panel == null) panel = canvas.gameObject.AddComponent<SettingsPanel>();

            panel.masterSlider = FindIn<Slider>(canvas.transform, "Master volume/MasterSlider");
            panel.musicSlider = FindIn<Slider>(canvas.transform, "Music volume/MasterSlider");
            panel.graphicsButtons = new[] { Btn(canvas, "LowBtn"), Btn(canvas, "MedBtn"), Btn(canvas, "HighBtn") };
            panel.difficultyButtons = new[] { Btn(canvas, "EASYBtn"), Btn(canvas, "NORMALBtn"), Btn(canvas, "HARDBtn") };
            panel.subtitlesOnButton = Btn(canvas, "ONBtn");
            panel.subtitlesOffButton = Btn(canvas, "OFFBtn");

            if (panel.masterSlider != null && !Has(panel.masterSlider.onValueChanged, panel, "SetMaster"))
                UnityEventTools.AddPersistentListener(panel.masterSlider.onValueChanged, new UnityAction<float>(panel.SetMaster));
            if (panel.musicSlider != null && !Has(panel.musicSlider.onValueChanged, panel, "SetMusic"))
                UnityEventTools.AddPersistentListener(panel.musicSlider.onValueChanged, new UnityAction<float>(panel.SetMusic));
            for (int i = 0; i < 3; i++)
            {
                Button g = panel.graphicsButtons[i], d = panel.difficultyButtons[i];
                if (g != null && !Has(g.onClick, panel, "SetGraphics")) UnityEventTools.AddIntPersistentListener(g.onClick, panel.SetGraphics, i);
                if (d != null && !Has(d.onClick, panel, "SetDifficulty")) UnityEventTools.AddIntPersistentListener(d.onClick, panel.SetDifficulty, i);
            }
            if (panel.subtitlesOnButton != null && !Has(panel.subtitlesOnButton.onClick, panel, "SetSubtitles"))
                UnityEventTools.AddBoolPersistentListener(panel.subtitlesOnButton.onClick, panel.SetSubtitles, true);
            if (panel.subtitlesOffButton != null && !Has(panel.subtitlesOffButton.onClick, panel, "SetSubtitles"))
                UnityEventTools.AddBoolPersistentListener(panel.subtitlesOffButton.onClick, panel.SetSubtitles, false);

            EditorUtility.SetDirty(panel);
            EditorSceneManager.MarkSceneDirty(s);
            Debug.Log("Apply Final Polish: Settings wired (master " + (panel.masterSlider != null) + ", music " + (panel.musicSlider != null) + ").");
        }
        if (opened) { EditorSceneManager.SaveScene(s); EditorSceneManager.CloseScene(s, true); }
    }

    // ------------------------------------------------------------------ 3a. Warden
    static void WireWarden()
    {
        WardenAI ai = Object.FindFirstObjectByType<WardenAI>(FindObjectsInactive.Include);
        WardenVoice voice = Object.FindFirstObjectByType<WardenVoice>(FindObjectsInactive.Include);
        if (ai == null || voice == null) { Debug.LogWarning("Apply Final Polish: Warden or WardenVoice not found."); return; }
        Undo.RecordObject(ai, "Warden lines");
        foreach (UnityEvent e in new[] { ai.onBeamNoticed, ai.onSpotted, ai.onLostYou })
            if (!Has(e, voice, "SayRandom")) UnityEventTools.AddPersistentListener(e, new UnityAction(voice.SayRandom));
        EditorUtility.SetDirty(ai);
        Debug.Log("Apply Final Polish: Warden speaks when he notices your beam, spots you and loses you (WardenAI events).");
    }

    // ------------------------------------------------------------------ 3b. knock + dial tone
    static void HubSounds()
    {
        AudioClip knock = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/hub_knock.wav");
        AudioClip dial = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/hub_dial_tone.wav");

        GameObject parent = Find("DemoAudio_Auto");
        if (parent == null) { parent = new GameObject("DemoAudio_Auto"); Undo.RegisterCreatedObjectUndo(parent, "audio"); }

        // Knock behind the locked Treatment door, once, when the register is first read (A1-6 -> A1-7)
        GameObject treat = Find("Treatment-Door-Hinge");
        GameObject reg = Find("Register");
        if (knock != null && treat != null)
        {
            GameObject k = Find("Hub_Knock");
            if (k == null) { k = new GameObject("Hub_Knock"); Undo.RegisterCreatedObjectUndo(k, "knock"); k.transform.SetParent(parent.transform); }
            k.transform.position = BoundsOf(treat).center;
            AudioSource src = k.GetComponent<AudioSource>();
            if (src == null) src = k.AddComponent<AudioSource>();
            src.clip = knock; src.playOnAwake = false; src.loop = false; src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear; src.minDistance = 2f; src.maxDistance = 30f; src.volume = 1f;
            ReadableInteractable r = reg != null ? reg.GetComponent<ReadableInteractable>() : null;
            if (r != null && !Has(r.onFirstRead, src, "Play"))
            {
                Undo.RecordObject(r, "knock");
                UnityEventTools.AddPersistentListener(r.onFirstRead, new UnityAction(src.Play));
                EditorUtility.SetDirty(r);
            }
            Debug.Log("Apply Final Polish: knock at the Treatment door, played by Register > On First Read.");
        }

        // Desk phone on the reception desk with a quiet looping dial tone
        GameObject desk = Find("Reception-island");
        if (desk != null)
        {
            GameObject phone = Place(ArtAsm + "Assembly_DeskPhone.prefab", "Art_DeskPhone", desk, OnTop(desk, 1.4f), Quaternion.Euler(0f, 180f, 0f));
            if (phone != null && dial != null)
            {
                AudioSource src = phone.GetComponent<AudioSource>();
                if (src == null) src = phone.AddComponent<AudioSource>();
                src.clip = dial; src.playOnAwake = true; src.loop = true; src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear; src.minDistance = 0.5f; src.maxDistance = 6f; src.volume = 0.35f;
                Debug.Log("Apply Final Polish: dial tone on the desk phone (reception).");
            }
        }
    }

    // ------------------------------------------------------------------ 3c. art
    static void ArtSwaps()
    {
        GameObject desk = Find("Reception-island");
        if (desk != null && Place(Art + "Prop_ReceptionIsland.prefab", "Art_ReceptionIsland", desk, Bottom(desk), desk.transform.rotation, BoundsOf(desk)) != null)
        {
            HideRenderer(desk);
            GameObject old = Find("Reception_Desk");
            if (old != null) foreach (Renderer r in old.GetComponentsInChildren<Renderer>()) HideRenderer(r.gameObject);
        }

        GameObject reg = Find("Register");
        if (reg != null && Place(Art + "Prop_Ledger.prefab", "Art_Ledger", reg, Bottom(reg), reg.transform.rotation) != null)
            HideRenderer(reg);

        DoorLeaf("Treatment-door-slab", Art + "Door_Treatment.prefab");
        DoorLeaf("Records-door-slab", Art + "Door_Leaf_Plain.prefab");
        DoorLeaf("Fire-Door", Art + "Door_Fire_Steel.prefab");

        GameObject vs = Find("Vestibule light switch");
        if (vs != null && vs.transform.childCount > 0) HideRenderer(vs);

        // Dressing: door signs, clock, bench (front assumed +Z; if one faces the wall, set its Rotation Y + 180)
        Vector3 hub = new Vector3(0f, 0f, -25f);
        GameObject tslab = Find("Treatment-door-slab"), rslab = Find("Records-door-slab");
        if (tslab != null) OnWall(Art + "Sign_TreatmentWing.prefab", "Art_Sign_Treatment", new Vector3(hub.x, BoundsOf(tslab).max.y + 0.35f, BoundsOf(tslab).center.z), Vector3.left);
        if (rslab != null) OnWall(Art + "Sign_Records.prefab", "Art_Sign_Records", new Vector3(hub.x, BoundsOf(rslab).max.y + 0.35f, BoundsOf(rslab).center.z), Vector3.right);
        OnWall(ArtAsm + "Assembly_WallClock.prefab", "Art_WallClock", new Vector3(-6f, 2.6f, -25f), Vector3.back);
        OnFloorAgainstWall(Art + "Prop_WaitingBench.prefab", "Art_WaitingBench", new Vector3(-6f, 0.5f, -22f), Vector3.forward);
    }

    // ------------------------------------------------------------------ 3d. batteries
    // Few on purpose (tension): one per area on the critical path, more toward the Warden section.
    // (id, x, z): dropped onto whatever surface is below (floor or a desk top).
    static readonly (string id, float x, float z)[] BatterySpots =
    {
        ("battery-hub-pillar",   -6.3f, -27.5f),   // Hub, beside the SW pillar
        ("battery-vestibule",    13.4f, -23.9f),   // Records vestibule corner, after the REC. key
        ("battery-records-hall",  7.0f, -38.6f),   // Records corridor, on the walk to the fuse
        ("battery-alcove-desk",  12.9f, -46.5f),   // on the alcove desk, next to the fuse
    };

    static void PlaceBatteries()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BatteryPickup.prefab");
        if (prefab == null) { Debug.LogWarning("Apply Final Polish: Assets/Prefabs/BatteryPickup.prefab not found."); return; }
        GameObject holder = Find("Props");
        Physics.SyncTransforms();
        int placed = 0;
        foreach (var spot in BatterySpots)
        {
            string name = "Battery_" + spot.id;
            if (Find(name) != null) continue;
            Vector3 top = new Vector3(spot.x, 2.6f, spot.z);
            if (!Physics.Raycast(top, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore))
            { Debug.LogWarning("Apply Final Polish: no floor under " + name); continue; }

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
            Undo.RegisterCreatedObjectUndo(go, name);
            go.name = name;
            if (holder != null) go.transform.SetParent(holder.transform, true);
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            go.transform.position = hit.point;
            Bounds b = BoundsOf(go);
            go.transform.position += Vector3.up * (hit.point.y - b.min.y + 0.005f);

            BatteryPickup bp = go.GetComponent<BatteryPickup>();
            if (bp != null) bp.saveId = spot.id;
            placed++;
        }
        Debug.Log("Apply Final Polish: " + placed + " batteries placed (Props/Battery_*). Move or delete any in the Scene view.");
    }

    static void DoorLeaf(string slabName, string prefab)
    {
        GameObject slab = Find(slabName);
        if (slab == null) return;
        if (Place(prefab, "Art_DoorLeaf", slab, BoundsOf(slab).center, Quaternion.identity, BoundsOf(slab), true) != null)
            HideRenderer(slab);
    }

    // ------------------------------------------------------------------ placing helpers
    // Places a prefab instance as a child of parent. With fit: rotated so its thin side matches the target's,
    // then scaled and centred to fill the target bounds. Without fit: its bottom-centre goes to 'at'.
    static GameObject Place(string prefabPath, string name, GameObject parent, Vector3 at, Quaternion rot, Bounds? fit = null, bool centre = false)
    {
        Transform existing = parent.transform.Find(name);
        if (existing != null) return existing.gameObject;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) { Debug.LogWarning("Apply Final Polish: missing " + prefabPath); return null; }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.scene);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.name = name;
        go.transform.SetPositionAndRotation(Vector3.zero, rot);
        go.transform.localScale = Vector3.one;

        if (fit.HasValue)
        {
            Bounds t = fit.Value;
            Bounds b = BoundsOf(go);
            if (ThinAxis(b.size) != ThinAxis(t.size) && ThinAxis(b.size) != 1 && ThinAxis(t.size) != 1)
            {
                go.transform.rotation = rot * Quaternion.Euler(0f, 90f, 0f);
                b = BoundsOf(go);
            }
            Vector3 k = new Vector3(Ratio(t.size.x, b.size.x), Ratio(t.size.y, b.size.y), Ratio(t.size.z, b.size.z));
            // scale in the object's own axes (map world-axis ratios through the rotation)
            Vector3 lx = go.transform.InverseTransformDirection(Vector3.right), ly = go.transform.InverseTransformDirection(Vector3.up), lz = go.transform.InverseTransformDirection(Vector3.forward);
            Vector3 local = new Vector3(
                Mathf.Abs(lx.x) * k.x + Mathf.Abs(ly.x) * k.y + Mathf.Abs(lz.x) * k.z,
                Mathf.Abs(lx.y) * k.x + Mathf.Abs(ly.y) * k.y + Mathf.Abs(lz.y) * k.z,
                Mathf.Abs(lx.z) * k.x + Mathf.Abs(ly.z) * k.y + Mathf.Abs(lz.z) * k.z);
            go.transform.localScale = local;
            b = BoundsOf(go);
            if (centre) go.transform.position += t.center - b.center;
            else go.transform.position += new Vector3(t.center.x - b.center.x, t.min.y - b.min.y, t.center.z - b.center.z);
        }
        else
        {
            Bounds b = BoundsOf(go);
            go.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
        }

        go.transform.SetParent(parent.transform, true);
        return go;
    }

    static void OnWall(string prefabPath, string name, Vector3 from, Vector3 dir)
    {
        if (Find(name) != null) return;
        Physics.SyncTransforms();
        if (!Physics.Raycast(from, dir, out RaycastHit hit, 15f)) { Debug.LogWarning("Apply Final Polish: no wall for " + name); return; }
        GameObject holder = Find("Props") ?? hit.collider.gameObject;
        GameObject go = Place(prefabPath, name, holder, hit.point, Quaternion.LookRotation(hit.normal));
        if (go == null) return;
        Bounds b = BoundsOf(go);
        // centre on the hit point, then push out so its back touches the wall
        go.transform.position += hit.point - b.center;
        b = BoundsOf(go);
        float depth = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(hit.normal.x), Mathf.Abs(hit.normal.y), Mathf.Abs(hit.normal.z))));
        go.transform.position += hit.normal * (depth + 0.01f);
    }

    static void OnFloorAgainstWall(string prefabPath, string name, Vector3 from, Vector3 dir)
    {
        if (Find(name) != null) return;
        Physics.SyncTransforms();
        if (!Physics.Raycast(from, dir, out RaycastHit wall, 15f)) { Debug.LogWarning("Apply Final Polish: no wall for " + name); return; }
        GameObject holder = Find("Props") ?? wall.collider.gameObject;
        GameObject go = Place(prefabPath, name, holder, wall.point, Quaternion.LookRotation(wall.normal));
        if (go == null) return;
        Bounds b = BoundsOf(go);
        float depth = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(wall.normal.x), 0f, Mathf.Abs(wall.normal.z))));
        Vector3 p = wall.point + wall.normal * (depth + 0.05f);
        if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out RaycastHit floor, 5f)) p.y = floor.point.y;
        else p.y = 0f;
        go.transform.position += new Vector3(p.x - b.center.x, p.y - b.min.y, p.z - b.center.z);
    }

    static Vector3 Bottom(GameObject go) { Bounds b = BoundsOf(go); return new Vector3(b.center.x, b.min.y, b.center.z); }
    static Vector3 OnTop(GameObject go, float xOffset) { Bounds b = BoundsOf(go); return new Vector3(b.center.x + xOffset, b.max.y, b.center.z); }
    static float Ratio(float a, float b) { return b < 0.0001f ? 1f : a / b; }
    static int ThinAxis(Vector3 s) { return s.x <= s.y && s.x <= s.z ? 0 : (s.y <= s.z ? 1 : 2); }

    static void HideRenderer(GameObject go)
    {
        Renderer r = go.GetComponent<Renderer>();
        if (r == null || !r.enabled) return;
        Undo.RecordObject(r, "Hide greybox");
        r.enabled = false;
    }

    static Bounds BoundsOf(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        Bounds b = default; bool any = false;
        foreach (Renderer r in rs)
        {
            if (r is ParticleSystemRenderer) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any)
        {
            Collider c = go.GetComponentInChildren<Collider>();
            return c != null ? c.bounds : new Bounds(go.transform.position, Vector3.one * 0.2f);
        }
        return b;
    }

    // ------------------------------------------------------------------ small helpers
    static GameObject NewCanvas(Transform parent, string name, int order)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent, false);
        go.layer = 5;
        Canvas c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        CanvasScaler s = go.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;
        return go;
    }

    static GameObject UI(Transform parent, string name, params System.Type[] comps)
    {
        var types = new System.Collections.Generic.List<System.Type> { typeof(RectTransform) };
        types.AddRange(comps);
        GameObject go = new GameObject(name, types.ToArray());
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static T FindIn<T>(Transform root, string pathEnd) where T : Component
    {
        foreach (T c in root.GetComponentsInChildren<T>(true))
        {
            string p = c.name;
            Transform t = c.transform.parent;
            if (t != null) p = t.name.Trim() + "/" + p;
            if (p == pathEnd) return c;
        }
        return null;
    }

    static Button Btn(Canvas canvas, string name)
    {
        foreach (Button b in canvas.GetComponentsInChildren<Button>(true)) if (b.name.Trim() == name) return b;
        return null;
    }

    static bool Has(UnityEventBase e, Object target, string method)
    {
        for (int i = 0; i < e.GetPersistentEventCount(); i++)
            if (e.GetPersistentTarget(i) == target && e.GetPersistentMethodName(i) == method) return true;
        return false;
    }

    static GameObject Find(string name)
    {
        Scene active = SceneManager.GetActiveScene();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go.name.Trim() == name && go.scene == active) return go;
        return null;
    }
}
#endif
