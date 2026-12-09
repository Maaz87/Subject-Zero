#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Editor-only helper. It never runs in the game or the build.
// Menu: Tools > Hollowmere > Apply Horror Lighting
// In the OPEN scene it:
//  1. turns on dark fog,
//  2. adds a Global Volume called HorrorLook using Assets/Art/Lighting/HorrorLook_Profile,
//  3. dims the Directional Light to 0.1,
//  4. adds ceiling lamps (a light + Noor's dirty lamp model) every few metres:
//     corridor = weak amber emergency lights, always on (under HorrorLights_Auto);
//     main hub = cold ceiling lights placed under HallLighting, so they stay off until the fuse.
// Running it again replaces HorrorLights_Auto, so it never doubles up.
// Undo with Ctrl+Z (fog has to be switched off by hand in Window > Rendering > Lighting). Nothing is saved until you press Ctrl+S.
public static class HorrorLightingPass
{
    // Floors that get lamps. Only active objects are used, so the old hidden greybox is skipped.
    static readonly string[] FloorNames = { "Cor_Floor", "Corridor_Floor", "Hub_Floor" };
    const float Spacing = 5f;          // metres between lamps
    const string RootName = "HorrorLights_Auto";
    const string ProfilePath = "Assets/Art/Lighting/HorrorLook_Profile.asset";
    const string LampPrefabPath = "Assets/Art/Prefabs/Single/Prop_CeilingLamp_Dirty.prefab";

    [MenuItem("Tools/Hollowmere/Apply Horror Lighting")]
    static void Apply()
    {
        Undo.SetCurrentGroupName("Apply Horror Lighting");
        int group = Undo.GetCurrentGroup();

        // 1. Fog
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.043f, 0.051f, 0.063f);
        RenderSettings.fogDensity = 0.05f;

        // 2. Global Volume
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile == null) Debug.LogWarning("HorrorLightingPass: profile not found at " + ProfilePath);
        GameObject volGo = GameObject.Find("HorrorLook");
        if (volGo == null && profile != null)
        {
            volGo = new GameObject("HorrorLook");
            Undo.RegisterCreatedObjectUndo(volGo, "Volume");
            Volume v = volGo.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 0;
            v.sharedProfile = profile;
        }

        // 3. Directional Light
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional)
            {
                Undo.RecordObject(l, "Dim sun");
                l.intensity = 0.1f;
            }
        }

        // 4. Ceiling lamps
        GameObject old = GameObject.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Lamps");

        GameObject lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LampPrefabPath);

        // Story rule: before the fuse the power is out. The Hub's ceiling lights must stay dark
        // until PowerEvent switches on the HallLighting object, so Hub lights go under HallLighting
        // (PowerEvent turns every light under it on, one after another). If HallLighting is not
        // found, Hub lights go under HorrorLights_Auto and are always on.
        GameObject hallLighting = null;
        foreach (GameObject g in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (g.name == "HallLighting" && g.scene.IsValid()) hallLighting = g;
        if (hallLighting != null)
        {
            foreach (Transform child in hallLighting.GetComponentsInChildren<Transform>(true))
                if (child != null && child.name.StartsWith("HubPower_Lamp_")) Undo.DestroyObjectImmediate(child.gameObject);
        }

        int lamps = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (!go.activeInHierarchy) continue;
            if (System.Array.IndexOf(FloorNames, go.name) < 0) continue;
            bool isHub = go.name.StartsWith("Hub");

            Bounds b;
            Renderer r = go.GetComponent<Renderer>();
            Collider c = go.GetComponent<Collider>();
            if (r != null) b = r.bounds;
            else if (c != null) b = c.bounds;
            else continue;

            bool alongX = b.size.x >= b.size.z;
            float length = alongX ? b.size.x : b.size.z;
            int count = Mathf.Max(1, Mathf.RoundToInt(length / Spacing));
            float step = length / count;

            for (int i = 0; i < count; i++)
            {
                float offset = -length / 2f + step * (i + 0.5f);
                Vector3 p = b.center + (alongX ? new Vector3(offset, 0f, 0f) : new Vector3(0f, 0f, offset));
                p.y = b.max.y;

                // Find the ceiling straight above (needs a collider on it); fall back to 3.2 m.
                float ceilingY = p.y + 3.2f;
                RaycastHit hit;
                if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.up, out hit, 10f)) ceilingY = hit.point.y;

                GameObject lamp;
                Light light;
                if (isHub && hallLighting != null)
                {
                    // Hub: cold fluorescent ceiling lights that come back with the power.
                    lamp = new GameObject("HubPower_Lamp_" + (i + 1));
                    Undo.RegisterCreatedObjectUndo(lamp, "Lamp");
                    lamp.transform.SetParent(hallLighting.transform);
                    light = lamp.AddComponent<Light>();
                    light.color = new Color(0.85f, 0.93f, 1f);
                    light.intensity = 2.5f;
                    light.range = 8f;
                    light.enabled = false;   // PowerEvent turns it on
                }
                else
                {
                    // Corridor (and Hub if no HallLighting): weak amber emergency light, always on.
                    lamp = new GameObject(go.name + "_Emergency_" + (i + 1));
                    lamp.transform.SetParent(root.transform);
                    light = lamp.AddComponent<Light>();
                    light.color = new Color(1f, 0.6f, 0.3f);
                    light.intensity = 1.1f;
                    light.range = 5.5f;
                }
                lamp.transform.position = new Vector3(p.x, ceilingY - 0.35f, p.z);
                light.type = LightType.Point;
                light.shadows = (i % 2 == 0) ? LightShadows.Soft : LightShadows.None;

                if (i % 2 == 1)   // every second lamp flickers
                {
                    LightFlicker f = lamp.AddComponent<LightFlicker>();
                    f.amount = 0.35f;
                }

                if (lampPrefab != null)
                {
                    GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(lampPrefab, root.transform);
                    model.transform.position = new Vector3(p.x, ceilingY, p.z);
                    // Move the model so its top touches the ceiling.
                    Renderer mr = model.GetComponentInChildren<Renderer>();
                    if (mr != null) model.transform.position += Vector3.up * (ceilingY - mr.bounds.max.y);
                }
                lamps++;
            }
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("HorrorLightingPass: fog on, volume set, added " + lamps + " ceiling lamps. Ctrl+Z to undo, Ctrl+S to keep.");
    }
}
#endif
