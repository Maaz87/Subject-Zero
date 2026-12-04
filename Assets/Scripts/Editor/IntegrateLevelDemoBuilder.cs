#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class IntegrateLevelDemoBuilder
{
    [MenuItem("Subject-Zero/Integrate Phase 1 Into Level_Demo")]
    public static void IntegratePhase1()
    {
        // 1. Open Level_Demo.unity
        string scenePath = "Assets/Scenes/Level_Demo.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError($"Failed to open scene at {scenePath}");
            return;
        }

        // 2. Create or find existing parent root GameObject
        const string parentName = "--- PHASE 1 INTERACTABLES ---";
        GameObject parentObj = GameObject.Find(parentName);
        if (parentObj == null)
        {
            parentObj = new GameObject(parentName);
            Undo.RegisterCreatedObjectUndo(parentObj, "Create Phase 1 Interactables Root");
        }
        else
        {
            // Clear existing children if re-running so we don't duplicate
            int childCount = parentObj.transform.childCount;
            for (int i = childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(parentObj.transform.GetChild(i).gameObject);
            }
        }

        // 3. Load Prefabs
        GameObject docPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Interactables/PF_Document_Base.prefab");
        GameObject tapePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Interactables/PF_Tape_Base.prefab");
        GameObject hidingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Interactables/PF_HidingSpot_Base.prefab");

        if (docPrefab == null) Debug.LogWarning("PF_Document_Base.prefab not found at expected path.");
        if (tapePrefab == null) Debug.LogWarning("PF_Tape_Base.prefab not found at expected path.");
        if (hidingPrefab == null) Debug.LogWarning("PF_HidingSpot_Base.prefab not found at expected path.");

        // 4. Search scene for anchor GameObjects ("Records_Door", "Treatment", "Warden")
        Transform recordsDoor = FindObjectContaining("Records_Door");
        Transform treatment = FindObjectContaining("Treatment");
        Transform warden = FindObjectContaining("Warden");

        Vector3 fallbackPos = Vector3.zero;

        // Instance 1: Document near Records_Door
        if (docPrefab != null)
        {
            Vector3 pos = recordsDoor != null ? recordsDoor.position + new Vector3(1.2f, 0.9f, 0.5f) : fallbackPos + new Vector3(1.2f, 0.9f, 0.5f);
            InstantiatePrefab(docPrefab, parentObj.transform, pos, "PF_Document_Instance_1");
        }

        // Instance 2: Document near Treatment
        if (docPrefab != null)
        {
            Vector3 pos = treatment != null ? treatment.position + new Vector3(-1.2f, 0.9f, 0.5f) : fallbackPos + new Vector3(-1.2f, 0.9f, 0.5f);
            InstantiatePrefab(docPrefab, parentObj.transform, pos, "PF_Document_Instance_2");
        }

        // Instance 3: Tape near Treatment
        if (tapePrefab != null)
        {
            Vector3 pos = treatment != null ? treatment.position + new Vector3(1.2f, 0.9f, -0.5f) : fallbackPos + new Vector3(1.2f, 0.9f, -0.5f);
            InstantiatePrefab(tapePrefab, parentObj.transform, pos, "PF_Tape_Instance");
        }

        // Instance 4: Hiding spot 1
        if (hidingPrefab != null)
        {
            Vector3 pos = warden != null ? warden.position + new Vector3(2.2f, 0f, 1.5f) : (treatment != null ? treatment.position + new Vector3(2.2f, 0f, 1.5f) : fallbackPos + new Vector3(2.2f, 0f, 1.5f));
            InstantiatePrefab(hidingPrefab, parentObj.transform, pos, "PF_HidingSpot_Instance_1");
        }

        // Instance 5: Hiding spot 2
        if (hidingPrefab != null)
        {
            Vector3 pos = warden != null ? warden.position + new Vector3(-2.2f, 0f, -2.0f) : (treatment != null ? treatment.position + new Vector3(-2.2f, 0f, -2.0f) : fallbackPos + new Vector3(-2.2f, 0f, -2.0f));
            InstantiatePrefab(hidingPrefab, parentObj.transform, pos, "PF_HidingSpot_Instance_2");
        }

        // 5. Save scene
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Phase 1 integrated into Level_Demo.unity successfully!");
    }

    private static Transform FindObjectContaining(string searchTerm)
    {
        foreach (var obj in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (obj.name.Contains(searchTerm))
            {
                return obj.transform;
            }
        }
        return null;
    }

    private static void InstantiatePrefab(GameObject prefab, Transform parent, Vector3 position, string instanceName)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (instance != null)
        {
            instance.name = instanceName;
            instance.transform.SetParent(parent, false);
            instance.transform.position = position;
            Undo.RegisterCreatedObjectUndo(instance, $"Instantiate {instanceName}");
        }
    }
}
#endif
