using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CreateArtPrefabs
{
    const string ModelsPath = "Assets/Art/Models";
    const string SinglePath = "Assets/Art/Prefabs/Single";
    const string AssemblyPath = "Assets/Art/Prefabs/Assemblies";
    const string ScenePath = "Assets/Art/Scenes/Art_Prefabs.unity";

    struct Part
    {
        public string model;
        public Vector3 pos;
        public Part(string model, float x, float y, float z)
        {
            this.model = model;
            this.pos = new Vector3(x, y, z);
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static GameObject LoadModel(string name)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(ModelsPath + "/" + name + ".fbx");
    }

    static GameObject SaveAndClose(GameObject go, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject Build(string name, Part[] parts)
    {
        GameObject root = new GameObject(name);
        foreach (Part p in parts)
        {
            GameObject model = LoadModel(p.model);
            if (model == null)
            {
                Debug.LogWarning("Missing model: " + p.model);
                continue;
            }
            GameObject child = Object.Instantiate(model, root.transform);
            child.name = p.model;
            child.transform.localPosition = p.pos;
            child.transform.localRotation = Quaternion.identity;
        }
        return SaveAndClose(root, AssemblyPath + "/" + name + ".prefab");
    }

    static void PlaceInScene(GameObject prefab, int index, int perRow, float spacing)
    {
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.transform.position = new Vector3((index % perRow) * spacing, 0f, (index / perRow) * spacing);
    }

    [MenuItem("Tools/Hollowmere/Create Prefabs And Showcase Scene")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder(SinglePath);
        EnsureFolder(AssemblyPath);
        EnsureFolder("Assets/Art/Scenes");

        // 1) one prefab for every FBX
        List<GameObject> singles = new List<GameObject>();
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { ModelsPath }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) continue;
            GameObject copy = Object.Instantiate(model);
            copy.name = model.name;
            singles.Add(SaveAndClose(copy, SinglePath + "/" + model.name + ".prefab"));
        }

        // 2) combined prefabs (related parts together, parts stay separate children)
        List<GameObject> assemblies = new List<GameObject>();
        Part frame = new Part("Door_Frame_Std", 0, 0, 0);
        assemblies.Add(Build("Assembly_Door_Plain", new[] { frame, new Part("Door_Leaf_Plain", -0.55f, 0, 0) }));
        assemblies.Add(Build("Assembly_Door_Window", new[] { frame, new Part("Door_Leaf_Window", -0.55f, 0, 0), new Part("Door_Leaf_Window_Glass", -0.55f, 0, 0) }));
        assemblies.Add(Build("Assembly_Door_Fire", new[] { frame, new Part("Door_Fire_Steel", -0.55f, 0, 0) }));
        assemblies.Add(Build("Assembly_Door_Swing", new[] { frame, new Part("Door_Swing_Vestibule", -0.55f, 0, 0) }));
        assemblies.Add(Build("Assembly_Door_Treatment", new[] { frame, new Part("Door_Treatment", -0.55f, 0, 0), new Part("Door_Treatment_Glass", -0.55f, 0, 0) }));
        assemblies.Add(Build("Assembly_FuseBox", new[] { new Part("Prop_FuseBox", 0, 0, 0), new Part("Prop_FuseBox_Door", -0.23f, 0.12f, 0.02f) }));
        assemblies.Add(Build("Assembly_Locker_Hub", new[] { new Part("Prop_Locker_Hub", 0, 0, 0), new Part("Prop_Locker_Hub_Door", -0.47f, -0.5f, 0.03f) }));
        assemblies.Add(Build("Assembly_Locker_Alcove", new[] { new Part("Prop_Locker_Alcove", 0, 0, 0), new Part("Prop_Locker_Alcove_Door", -0.37f, -0.25f, 0.03f) }));
        assemblies.Add(Build("Assembly_DeskPhone", new[] { new Part("Prop_DeskPhone", 0, 0, 0), new Part("Prop_DeskPhone_Handset", 0, -0.025f, 0.12f) }));
        assemblies.Add(Build("Assembly_WallClock", new[] { new Part("Prop_WallClock", 0, 0, 0), new Part("Prop_WallClock_HourHand", 0, 0.05f, 0), new Part("Prop_WallClock_MinuteHand", 0, 0.054f, 0) }));
        assemblies.Add(Build("Assembly_WardShutter", new[] { new Part("Prop_WardShutter_Frame", 0, 0, 0), new Part("Prop_WardShutter_Panel", 0, 0, 0), new Part("Prop_Chain", 0, -0.06f, 1.0f), new Part("Prop_Padlock", 0, -0.07f, 0.92f) }));

        // 3) separate showcase scene (Level_Demo is not touched)
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        float spacing = 8f;
        int perRow = 10;
        int index = 0;
        foreach (GameObject prefab in assemblies) PlaceInScene(prefab, index++, perRow, spacing);
        index = perRow * 3;
        foreach (GameObject prefab in singles) PlaceInScene(prefab, index++, perRow, spacing);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Created " + singles.Count + " single prefabs and " + assemblies.Count + " assembly prefabs. Scene: " + ScenePath);
    }
}