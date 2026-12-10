#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Editor-only. Two menu items (run with Level_Demo open, then Ctrl+S):
//
// Tools > Hollowmere > Dress Level With My Horror Packs
//   Places props from the team's own Asset Store packs (PBR - Hospital Horror Pack Free, Horror Assets,
//   Horror Game Bloodied Bucket Prop) under "Dressing_Owned". Swaps two of the CC0 props for better ones
//   (the Hub bed and the corridor wheelchair are switched off, not deleted). Converts the Horror Assets
//   materials from Built-in Standard to URP Lit so they aren't pink. Sizes are checked and fixed if a model
//   comes in at the wrong scale. Decoration only: no scripts.
//
// Tools > Hollowmere > Hub Lights On Fuse
//   Adds six ceiling lamps (Hospital pack lamp model + a Point Light each) over the dark ends of the Hub,
//   as children of Lights/HallLighting. PowerEvent already switches every light under HallLighting on, one
//   after another, when the fuse goes in (and RestoreInstant does it at once when a later checkpoint loads),
//   so no new wiring is needed: before the fuse the Hub is dim, after it the whole Hub lights up.
public static class OwnedHorrorDressing
{
    struct Item
    {
        public string prefab, replaces; public float x, z, yaw, expectH, lift; public Vector3 wall; public bool block;
        public Item(string prefab, float x, float z, float yaw, Vector3 wall, float expectH, bool block, float lift = 0f, string replaces = null)
        { this.prefab = prefab; this.x = x; this.z = z; this.yaw = yaw; this.wall = wall; this.expectH = expectH; this.block = block; this.lift = lift; this.replaces = replaces; }
    }

    const string Hosp = "Assets/Dnk_Dev/HospitalHorrorPack/Prefab/";
    const string HA = "Assets/Horror Assets/Prefabs/";
    const string Bucket = "Assets/Art/HorrorGameBucket/Prefab/bucketPrefab.prefab";

    static readonly Item[] Items =
    {
        // Hub: hospital bed with bedding replaces the bare CC0 bed frame (north wall, east side)
        new Item(Hosp + "P_BedBedding.prefab",  6.5f, -16.4f,  0f, Vector3.forward, 1.0f, true, 0f, "PH_old_bed_frame"),
        // Hub: rocking chair in the dark north-west corner, a doll on the floor beside it
        new Item(HA + "RockingChair.prefab",   -7.4f, -17.6f, 135f, Vector3.zero, 1.1f, true),
        new Item(HA + "HorrorDoll.prefab",     -6.2f, -16.9f, 200f, Vector3.zero, 0.45f, false),
        // Hub: painting on the west wall between the shelves and the Treatment door
        new Item(HA + "Painting.prefab",       -9.9f, -21.6f,  0f, Vector3.left, 0.8f, false, 1.35f),
        // Corridor: the better wheelchair replaces the CC0 one
        new Item(HA + "WheelChair.prefab",     -0.8f,  -9.0f,  0f, Vector3.left, 1.0f, true, 0f, "PH_wheelchair_01"),
        // Corridor: bloodied bucket by the wet floor sign
        new Item(Bucket,                        0.5f, -13.0f, 30f, Vector3.zero, 0.35f, false),
        // Medical Room: bare hospital bed on the west wall, a medicine box on the east wall
        new Item(Hosp + "P_Bed_01.prefab",     -4.9f,  7.8f,   0f, Vector3.left, 1.0f, true),
        new Item(Hosp + "P_Med_box_01.prefab",  5.8f, 12.6f,   0f, Vector3.right, 0.6f, false, 1.3f),
    };

    // ---------------------------------------------------------------- props
    [MenuItem("Tools/Hollowmere/Dress Level With My Horror Packs")]
    static void Dress()
    {
        Scene level = SceneManager.GetActiveScene();
        if (level.name != "Level_Demo") { EditorUtility.DisplayDialog("Dress Level", "Open Level_Demo first, then run this again.", "OK"); return; }

        ConvertStandardMaterials("Assets/Horror Assets");
        ConvertStandardMaterials("Assets/Art/HorrorGameBucket");

        Undo.SetCurrentGroupName("Dress Level With My Horror Packs");
        int group = Undo.GetCurrentGroup();

        GameObject old = GameObject.Find("Dressing_Owned");
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject holder = new GameObject("Dressing_Owned");
        Undo.RegisterCreatedObjectUndo(holder, "Dressing");

        GameObject cc0 = GameObject.Find("Dressing_CC0");
        Physics.SyncTransforms();
        int placed = 0;
        foreach (Item it in Items)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(it.prefab);
            if (prefab == null) { Debug.LogWarning("Horror packs: missing " + it.prefab); continue; }

            if (!string.IsNullOrEmpty(it.replaces) && cc0 != null)
                foreach (Transform c in cc0.transform)
                    if (c.name.StartsWith(it.replaces) && c.gameObject.activeSelf)
                    { Undo.RecordObject(c.gameObject, "Hide CC0"); c.gameObject.SetActive(false); }

            if (Place(prefab, it, holder.transform)) placed++;
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(level);
        Debug.Log("Horror packs: " + placed + " props placed under Dressing_Owned. Move any in the Scene view, then Ctrl+S.");
    }

    // Tools > Hollowmere > Place Dead Body: adds only the body (keeps anything you moved by hand).
    // Against the Hub's south wall: in the dark before the fuse, revealed when the new Hub lights come on.
    [MenuItem("Tools/Hollowmere/Place Dead Body")]
    static void DeadBody()
    {
        Scene level = SceneManager.GetActiveScene();
        if (level.name != "Level_Demo") { EditorUtility.DisplayDialog("Dead Body", "Open Level_Demo first, then run this again.", "OK"); return; }
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HA + "DeadBody.prefab");
        if (prefab == null) { Debug.LogWarning("Dead Body: missing " + HA + "DeadBody.prefab"); return; }
        ConvertStandardMaterials("Assets/Horror Assets");

        GameObject holder = GameObject.Find("Dressing_Owned");
        if (holder == null) { holder = new GameObject("Dressing_Owned"); Undo.RegisterCreatedObjectUndo(holder, "Dressing"); }
        Transform old = holder.transform.Find("DeadBody");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        Undo.SetCurrentGroupName("Place Dead Body");
        Physics.SyncTransforms();
        // expectH 0 = keep the pack's own scale; not a NavMesh blocker
        if (Place(prefab, new Item(HA + "DeadBody.prefab", -3.5f, -34.4f, 0f, Vector3.back, 0f, false), holder.transform))
            Debug.Log("Dead Body: placed against the Hub's south wall under Dressing_Owned. Move it in the Scene view if you like, then Ctrl+S.");
        EditorSceneManager.MarkSceneDirty(level);
    }

    static bool Place(GameObject prefab, Item it, Transform holder)
    {
        // wrap in a plain parent so we can scale/rotate/offset without touching the pack's prefab
        GameObject root = new GameObject(prefab.name);
        Undo.RegisterCreatedObjectUndo(root, prefab.name);
        root.transform.SetParent(holder, false);
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
        inst.transform.SetParent(root.transform, false);
        inst.transform.localPosition = Vector3.zero;

        // fix scale if the model is way off the expected real-world height
        Bounds b = BoundsOf(root);
        float h = b.size.y;
        if (it.expectH > 0f && h > 0.001f && (h > it.expectH * 2.5f || h < it.expectH / 2.5f))
            root.transform.localScale = Vector3.one * (it.expectH / h);

        // pivot to bottom-centre
        b = BoundsOf(root);
        inst.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);

        Vector3 p = new Vector3(it.x, 0f, it.z);
        root.transform.rotation = Quaternion.Euler(0f, it.yaw, 0f);
        if (it.wall != Vector3.zero)
        {
            // pick the facing (0 or 90 deg) that makes the piece thinnest against the wall, so flat things hang flat
            Vector3 axis = new Vector3(Mathf.Abs(it.wall.x), 0f, Mathf.Abs(it.wall.z));
            Quaternion bestQ = Quaternion.LookRotation(-it.wall); float best = float.MaxValue;
            foreach (float extra in new[] { 0f, 90f })
            {
                Quaternion q = Quaternion.LookRotation(-it.wall) * Quaternion.Euler(0f, extra + it.yaw, 0f);
                root.transform.SetPositionAndRotation(Vector3.zero, q);
                float d = Vector3.Dot(BoundsOf(root).extents, axis);
                if (extra == 0f || d < best - 0.05f) { best = d; bestQ = q; }
            }
            root.transform.rotation = bestQ;
            if (Physics.Raycast(new Vector3(it.x, 0.6f + it.lift, it.z), it.wall, out RaycastHit w, 3f, ~0, QueryTriggerInteraction.Ignore)
             || Physics.Raycast(new Vector3(it.x, 0.6f, it.z), it.wall, out w, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                root.transform.position = Vector3.zero;
                Bounds lb = BoundsOf(root);
                float half = Vector3.Dot(lb.extents, axis);
                float centreOff = Vector3.Dot(lb.center, it.wall);
                p = w.point - it.wall * (half + 0.02f) - it.wall * centreOff;
                if (it.wall.x != 0f) p.z = it.z; else p.x = it.x;
            }
        }

        root.SetActive(false);
        Physics.SyncTransforms();
        bool hit = Physics.Raycast(new Vector3(p.x, 2.6f, p.z), Vector3.down, out RaycastHit f, 4f, ~0, QueryTriggerInteraction.Ignore);
        root.SetActive(true);
        if (!hit) { Debug.LogWarning("Horror packs: no floor under " + prefab.name + " at " + p); Undo.DestroyObjectImmediate(root); return false; }
        p.y = f.point.y + it.lift;
        root.transform.position = p;

        // collider for the player, and a carving obstacle for big pieces so the Warden walks round them
        Bounds wb = BoundsOf(root);
        if (root.GetComponentInChildren<Collider>() == null && it.lift == 0f)
        {
            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.center = root.transform.InverseTransformPoint(wb.center);
            Vector3 s = root.transform.lossyScale;
            Vector3 sz = Quaternion.Inverse(root.transform.rotation) * wb.size;
            bc.size = new Vector3(Mathf.Abs(sz.x) / s.x, Mathf.Abs(sz.y) / s.y, Mathf.Abs(sz.z) / s.z);
        }
        if (it.block)
        {
            NavMeshObstacle o = root.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Box;
            BoxCollider bc = root.GetComponent<BoxCollider>();
            if (bc != null) { o.center = bc.center; o.size = bc.size; }
            o.carving = true;
        }
        return true;
    }

    // Built-in "Standard" -> URP Lit, keeping the textures
    static void ConvertStandardMaterials(string folder)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null || m.shader == null || !m.shader.name.StartsWith("Standard")) continue;
            Texture main = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            Color col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            Texture bump = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
            Texture mg = m.HasProperty("_MetallicGlossMap") ? m.GetTexture("_MetallicGlossMap") : null;
            Texture ao = m.HasProperty("_OcclusionMap") ? m.GetTexture("_OcclusionMap") : null;
            float gloss = m.HasProperty("_GlossMapScale") ? m.GetFloat("_GlossMapScale") : 0.5f;
            float metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            float smooth = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.5f;

            Undo.RecordObject(m, "Convert to URP");
            m.shader = lit;
            if (main != null) m.SetTexture("_BaseMap", main);
            m.SetColor("_BaseColor", col);
            if (bump != null) { m.SetTexture("_BumpMap", bump); m.EnableKeyword("_NORMALMAP"); }
            if (mg != null) { m.SetTexture("_MetallicGlossMap", mg); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", gloss); }
            else { m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); }
            if (ao != null) { m.SetTexture("_OcclusionMap", ao); m.EnableKeyword("_OCCLUSIONMAP"); }
            EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();
    }

    // ---------------------------------------------------------------- Hub lights
    static readonly Vector2[] LampSpots =
    {
        new Vector2(-6f, -18.5f), new Vector2(0f, -18.5f), new Vector2(6f, -18.5f),
        new Vector2(-6f, -31.5f), new Vector2(0f, -31.5f), new Vector2(6f, -31.5f),
    };

    [MenuItem("Tools/Hollowmere/Hub Lights On Fuse")]
    static void HubLights()
    {
        Scene level = SceneManager.GetActiveScene();
        if (level.name != "Level_Demo") { EditorUtility.DisplayDialog("Hub Lights", "Open Level_Demo first, then run this again.", "OK"); return; }

        PowerEvent power = Object.FindFirstObjectByType<PowerEvent>(FindObjectsInactive.Include);
        if (power == null || power.hallLights == null) { EditorUtility.DisplayDialog("Hub Lights", "No PowerEvent with Hall Lights set was found in Level_Demo.", "OK"); return; }

        Undo.SetCurrentGroupName("Hub Lights On Fuse");
        int group = Undo.GetCurrentGroup();

        Transform hall = power.hallLights.transform;
        Transform oldT = hall.Find("Hub_PowerLights");
        if (oldT != null) Undo.DestroyObjectImmediate(oldT.gameObject);
        GameObject g = new GameObject("Hub_PowerLights");
        Undo.RegisterCreatedObjectUndo(g, "Hub lights");
        g.transform.SetParent(hall, false);
        g.transform.position = Vector3.zero;

        // the lamp models stay visible all the time (HallLighting is switched off until the fuse), only the lights wait
        GameObject oldF = GameObject.Find("Hub_LampFixtures");
        if (oldF != null) Undo.DestroyObjectImmediate(oldF);
        GameObject fixtures = new GameObject("Hub_LampFixtures");
        Undo.RegisterCreatedObjectUndo(fixtures, "Hub lamp fixtures");

        GameObject lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Hosp + "P_Lamp.prefab");
        Physics.SyncTransforms();
        int i = 0;
        foreach (Vector2 s in LampSpots)
        {
            i++;
            float ceiling = 5f;
            if (Physics.Raycast(new Vector3(s.x, 1.5f, s.y), Vector3.up, out RaycastHit c, 8f, ~0, QueryTriggerInteraction.Ignore)) ceiling = c.point.y;

            GameObject lamp = new GameObject("Hub_CeilingLamp_" + i);
            Undo.RegisterCreatedObjectUndo(lamp, "lamp");
            lamp.transform.SetParent(g.transform, false);
            lamp.transform.position = new Vector3(s.x, ceiling, s.y);

            float lightY = ceiling - 0.6f;
            if (lampPrefab != null)
            {
                GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(lampPrefab, level);
                m.transform.SetParent(fixtures.transform, false);
                m.transform.position = new Vector3(s.x, ceiling, s.y);
                Bounds b = BoundsOf(m);
                if (b.size.y > 1.5f || b.size.y < 0.05f) m.transform.localScale = Vector3.one * (0.4f / Mathf.Max(b.size.y, 0.001f));
                b = BoundsOf(m);
                m.transform.position += new Vector3(0f, ceiling - b.max.y, 0f);   // hang from the ceiling
                lightY = BoundsOf(m).min.y - 0.15f;
            }

            GameObject lo = new GameObject("Light");
            lo.transform.SetParent(lamp.transform, false);
            lo.transform.position = new Vector3(s.x, lightY, s.y);
            Light l = lo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.86f, 0.93f, 1f);   // cold fluorescent
            l.intensity = 2.6f;
            l.range = 9f;
            l.shadows = LightShadows.None;
            l.enabled = false;                       // PowerEvent switches it on
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(level);
        Debug.Log("Hub Lights: 6 lamp models under Hub_LampFixtures, 6 lights under " + hall.name + "/Hub_PowerLights. The lights come on with the fuse.");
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
