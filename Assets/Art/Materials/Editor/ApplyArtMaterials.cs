using UnityEditor;
using UnityEngine;

public static class ApplyArtMaterials
{
    [MenuItem("Tools/Hollowmere/Apply Materials To Models")]
    public static void Apply()
    {
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art/Models" });
        int count = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.External;
            importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            importer.materialSearch = ModelImporterMaterialSearch.Everywhere;
            importer.SaveAndReimport();
            count++;
        }
        Debug.Log("Updated " + count + " models");
    }
}