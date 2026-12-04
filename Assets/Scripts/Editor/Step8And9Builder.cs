using UnityEngine;
using UnityEditor;

public class Step8And9Builder
{
    [MenuItem("Subject-Zero/Build Steps 8 and 9 Assets")]
    public static void BuildSteps8And9()
    {
        string prefabPath = "Assets/Resources/GameSystems.prefab";
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);

        if (prefabRoot != null)
        {
            if (prefabRoot.GetComponent<DifficultyGate>() == null)
            {
                prefabRoot.AddComponent<DifficultyGate>();
            }

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
            PrefabUtility.UnloadPrefabContents(prefabRoot);
            Debug.Log("Steps 8 and 9 built successfully!");
        }
        else
        {
            Debug.LogError("Failed to load GameSystems.prefab at " + prefabPath);
        }
    }
}
