using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public class Step6Builder : MonoBehaviour
{
    [MenuItem("Subject-Zero/Build Step 6 Assets")]
    public static void BuildStep6()
    {
        string prefabPath = "Assets/Prefabs/Interactables/PF_HidingSpot_Base.prefab";
        
        // Ensure directory exists
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Interactables"))
        {
            string[] folders = "Assets/Prefabs/Interactables".Split('/');
            string currentPath = folders[0];
            for (int i = 1; i < folders.Length; i++)
            {
                string nextPath = currentPath + "/" + folders[i];
                if (!AssetDatabase.IsValidFolder(nextPath))
                {
                    AssetDatabase.CreateFolder(currentPath, folders[i]);
                }
                currentPath = nextPath;
            }
        }

        // Create the locker object
        GameObject locker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        locker.name = "PF_HidingSpot_Base";
        locker.transform.localScale = new Vector3(1.2f, 2.2f, 1.2f);
        
        // Create children
        GameObject hidePoint = new GameObject("HidePoint");
        hidePoint.transform.SetParent(locker.transform);
        hidePoint.transform.localPosition = Vector3.zero;

        GameObject exitPoint = new GameObject("ExitPoint");
        exitPoint.transform.SetParent(locker.transform);
        exitPoint.transform.localPosition = new Vector3(0, 0, -1.4f);

        // Add script and wire references
        HidingSpot script = locker.AddComponent<HidingSpot>();
        SerializedObject so = new SerializedObject(script);
        so.FindProperty("hidePoint").objectReferenceValue = hidePoint.transform;
        so.FindProperty("exitPoint").objectReferenceValue = exitPoint.transform;
        so.ApplyModifiedProperties();

        // Save as prefab
        PrefabUtility.SaveAsPrefabAsset(locker, prefabPath);
        GameObject.DestroyImmediate(locker);

        // Place in Test_Phase1 scene
        string scenePath = "Assets/Scenes/Test_Phase1.unity";
        Scene testScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        
        GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefabAsset != null)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, testScene);
            instance.transform.position = new Vector3(3f, 1.1f, 2f);
        }

        EditorSceneManager.MarkSceneDirty(testScene);
        EditorSceneManager.SaveScene(testScene);

        Debug.Log("Step 6 Assets built successfully!");
    }
}
