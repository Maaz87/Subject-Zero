#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Editor-only. Menu: Tools > Hollowmere > Dress Level With CC0 Props   (run with Level_Demo open, then Ctrl+S)
// Uses the CC0 models downloaded from Poly Haven into Assets/Art/External/PolyHaven/<name>/ (see ASSETS.md).
//  1. Imports each one properly: normal map as Normal Map, packed AO/rough/metal map as linear.
//  2. Makes a URP Lit material (M_PH_<name>) and a prefab (Assets/Art/External/PolyHaven/Prefabs/PH_<name>)
//     with a Box Collider; big pieces also get a carving NavMeshObstacle so the Warden walks around them.
//  3. Places them in Level_Demo under "Dressing_CC0": Medical Room clutter, a wheelchair in the corridor,
//     shelves/cabinet/boxes/bed/bin/crates in the Hub, a clipboard on the reception desk, a fire alarm,
//     a stool and rack in the fuse alcove. Pure decoration: no scripts.
// Running it again rebuilds Dressing_CC0 (moves you made by hand to those objects are lost, so tweak after the final run).
public static class CC0DressingSetup
{
    const string Root = "Assets/Art/External/PolyHaven";

    static readonly HashSet<string> Metal = new HashSet<string> { "wheelchair_01", "metal_office_desk", "metal_trash_can", "metal_stool_01", "steel_frame_shelves_01", "worn_metal_rack", "fire_alarm", "drawer_cabinet", "old_bed_frame" };
    static readonly HashSet<string> Big = new HashSet<string> { "wheelchair_01", "old_bed_frame", "metal_office_desk", "steel_frame_shelves_01", "drawer_cabinet", "worn_metal_rack", "plastic_crate_01", "cardboard_box_01" };

    // name, x, z, yaw (deg), wall direction to back onto (zero = free-standing), extra height (0 = floor)
    struct Spot { public string m; public float x, z, yaw; public Vector3 wall; public string onTopOf; public Spot(string m, float x, float z, float yaw, Vector3 wall, string onTopOf = null) { this.m = m; this.x = x; this.z = z; this.yaw = yaw; this.wall = wall; this.onTopOf = onTopOf; } }

    static readonly Spot[] Spots =
    {
        // Medical Room (x -6..6, z 0..16): the cradle is at z 11, keep the middle clear
        new Spot("metal_stool_01",      3.4f,  9.2f,  20f, Vector3.zero),
        new Spot("vintage_crutches_01", 5.4f,  6.0f,   0f, Vector3.right),
        new Spot("trashbag",           -5.1f,  1.6f,  40f, Vector3.left),
        new Spot("medical_box",        -4.4f,  3.0f, -15f, Vector3.zero),
        // Corridor (narrow): one wheelchair against the west wall, a wet floor sign
        new Spot("wheelchair_01",      -0.8f, -9.0f,   0f, Vector3.left),
        new Spot("WetFloorSign_01",     0.9f, -12.0f,  25f, Vector3.zero),
        // Hub (x -10..10, z -15..-35); Treatment door at x -10 z -25 and Records door at x 10 z -25 stay clear
        new Spot("steel_frame_shelves_01", -9.0f, -18.5f, 0f, Vector3.left),
        new Spot("drawer_cabinet",         -9.0f, -31.5f, 0f, Vector3.left),
        new Spot("cardboard_box_01",       -8.2f, -33.6f, 12f, Vector3.zero),
        new Spot("cardboard_box_01",       -7.2f, -33.8f, -30f, Vector3.zero),
        new Spot("old_bed_frame",           6.5f, -16.4f, 0f, Vector3.forward),
        new Spot("metal_trash_can",         9.0f, -19.5f, 0f, Vector3.right),
        new Spot("plastic_crate_01",        8.8f, -33.4f, 8f, Vector3.right),
        new Spot("SchoolChair_01",         -3.2f, -17.0f, 160f, Vector3.zero),
        new Spot("metal_office_desk",       6.8f, -31.8f, 0f, Vector3.back),
        new Spot("clipboard",              -1.4f, -25.0f, 70f, Vector3.zero, "Reception-island"),
        new Spot("fire_alarm",              2.8f, -16.0f, 0f, Vector3.forward),
        // Fuse alcove (x 10.7..14.9, z -42.8..-47)
        new Spot("metal_stool_01",         12.0f, -44.2f, -35f, Vector3.zero),
        new Spot("worn_metal_rack",        11.2f, -43.6f, 0f, Vector3.left),
    };

    [MenuItem("Tools/Hollowmere/Dress Level With CC0 Props")]
    static void Run()
    {
        Scene level = SceneManager.GetActiveScene();
        if (level.name != "Level_Demo")
        {
            EditorUtility.DisplayDialog("Dress Level", "Open Level_Demo first, then run this again.", "OK");
            return;
        }

        var prefabs = new Dictionary<string, GameObject>();
        foreach (string dir in Directory.GetDirectories(Root))
        {
            string name = Path.GetFileName(dir);
            if (name == "Prefabs" || name == "Materials") continue;
            GameObject p = MakePrefab(name, dir.Replace('\\', '/'));
            if (p != null) prefabs[name] = p;
        }
        AssetDatabase.SaveAssets();

        Undo.SetCurrentGroupName("Dress Level");
        int group = Undo.GetCurrentGroup();

        GameObject old = GameObject.Find("Dressing_CC0");
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject holder = new GameObject("Dressing_CC0");
        Undo.RegisterCreatedObjectUndo(holder, "Dressing");

        Physics.SyncTransforms();
        int placed = 0;
        foreach (Spot s in Spots)
        {
            if (!prefabs.TryGetValue(s.m, out GameObject prefab)) { Debug.LogWarning("Dress Level: no model " + s.m); continue; }
            if (PlaceOne(prefab, s, holder.transform)) placed++;
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(level);
        Debug.Log("Dress Level: " + placed + " CC0 props placed under Dressing_CC0. Move any in the Scene view, then Ctrl+S.");
    }

    // ---------------------------------------------------------------- import + prefab
    static GameObject MakePrefab(string name, string dir)
    {
        string fbx = dir + "/" + name + ".fbx";
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (model == null) return null;

        string diff = dir + "/" + name + "_Diffuse.jpg", nor = dir + "/" + name + "_nor_gl.jpg", arm = dir + "/" + name + "_arm.jpg";
        SetImport(nor, TextureImporterType.NormalMap, false);
        SetImport(arm, TextureImporterType.Default, false);
        SetImport(diff, TextureImporterType.Default, true);

        // model import: no camera/lights, keep materials external (we assign our own)
        ModelImporter mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (mi != null && (mi.importCameras || mi.importLights))
        {
            mi.importCameras = false; mi.importLights = false;
            mi.SaveAndReimport();
            model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        }

        Directory.CreateDirectory(Root + "/Materials");
        string matPath = Root + "/Materials/M_PH_" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(lit);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        Texture2D d = AssetDatabase.LoadAssetAtPath<Texture2D>(diff), n = AssetDatabase.LoadAssetAtPath<Texture2D>(nor), a = AssetDatabase.LoadAssetAtPath<Texture2D>(arm);
        if (d != null) mat.SetTexture("_BaseMap", d);
        mat.SetColor("_BaseColor", new Color(0.85f, 0.85f, 0.82f));   // a little dirtier/darker to sit in the level
        if (n != null) { mat.SetTexture("_BumpMap", n); mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_BumpScale", 1f); }
        if (a != null) { mat.SetTexture("_OcclusionMap", a); mat.EnableKeyword("_OCCLUSIONMAP"); mat.SetFloat("_OcclusionStrength", 1f); }   // R channel = AO
        mat.SetFloat("_Metallic", Metal.Contains(name) ? 0.45f : 0f);
        mat.SetFloat("_Smoothness", Metal.Contains(name) ? 0.35f : 0.2f);
        EditorUtility.SetDirty(mat);

        Directory.CreateDirectory(Root + "/Prefabs");
        string prefabPath = Root + "/Prefabs/PH_" + name + ".prefab";
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
        GameObject root = new GameObject("PH_" + name);
        inst.transform.SetParent(root.transform, false);
        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>())
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
        }

        // pivot: bottom-centre of the model, so placing on a floor is exact
        Bounds b = BoundsOf(root);
        inst.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
        b = BoundsOf(root);

        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = b.center; bc.size = b.size;
        if (Big.Contains(name))
        {
            NavMeshObstacle o = root.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Box;
            o.center = b.center; o.size = b.size;
            o.carving = true;
        }
        GameObjectUtility.SetStaticEditorFlags(root, StaticEditorFlags.BatchingStatic);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void SetImport(string path, TextureImporterType type, bool srgb)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        if (ti.textureType == type && ti.sRGBTexture == srgb && ti.maxTextureSize == 1024) return;
        ti.textureType = type;
        ti.sRGBTexture = srgb;
        ti.maxTextureSize = 1024;
        ti.SaveAndReimport();
    }

    // ---------------------------------------------------------------- placing
    static bool PlaceOne(GameObject prefab, Spot s, Transform holder)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
        Undo.RegisterCreatedObjectUndo(go, prefab.name);
        go.transform.SetParent(holder, true);
        go.transform.rotation = Quaternion.Euler(0f, s.yaw, 0f);
        Vector3 p = new Vector3(s.x, 0f, s.z);

        if (s.wall != Vector3.zero)
        {
            // back onto the wall: face away from it, then slide until the back touches it
            if (Physics.Raycast(new Vector3(s.x, 0.6f, s.z), s.wall, out RaycastHit w, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                go.transform.rotation = Quaternion.LookRotation(-s.wall) * Quaternion.Euler(0f, s.yaw, 0f);
                go.transform.position = Vector3.zero;
                Bounds lb = BoundsOf(go);
                float half = Mathf.Abs(Vector3.Dot(lb.extents, new Vector3(Mathf.Abs(s.wall.x), 0f, Mathf.Abs(s.wall.z))));
                p = w.point - s.wall * (half + 0.03f);
                if (s.wall.x != 0f) p.z = s.z; else p.x = s.x;
            }
        }

        // drop onto the floor or a named surface
        float startY = 2.6f;
        if (!string.IsNullOrEmpty(s.onTopOf))
        {
            GameObject surface = GameObject.Find(s.onTopOf);
            if (surface != null) startY = BoundsOf(surface).max.y + 0.5f;
        }
        go.SetActive(false);   // don't hit ourselves
        Physics.SyncTransforms();
        bool hitFloor = Physics.Raycast(new Vector3(p.x, startY, p.z), Vector3.down, out RaycastHit f, 4f, ~0, QueryTriggerInteraction.Ignore);
        go.SetActive(true);
        if (!hitFloor) { Debug.LogWarning("Dress Level: no floor under " + prefab.name + " at " + p); Undo.DestroyObjectImmediate(go); return false; }
        p.y = f.point.y;
        if (s.m == "fire_alarm") p.y += 1.45f;   // wall-mounted at shoulder height
        go.transform.position = p;
        return true;
    }

    static Bounds BoundsOf(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.2f);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }
}
#endif
