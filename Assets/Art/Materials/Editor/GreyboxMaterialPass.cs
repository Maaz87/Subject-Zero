#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only helper. It never runs in the game or the build.
// Menu: Tools > Hollowmere > Apply Greybox Materials
// It gives every plain grey greybox surface in the OPEN scene one of the team's
// textured materials (Assets/Art/Materials, ambientCG CC0 textures), chosen by the object's name.
// It only changes the material slot: no object is moved, deleted or given a new collider.
// Undo with Ctrl+Z. Nothing is saved until you press Ctrl+S.
public static class GreyboxMaterialPass
{
    const string MatFolder = "Assets/Art/Materials/";

    [MenuItem("Tools/Hollowmere/Apply Greybox Materials")]
    static void Apply()
    {
        Material tile = Load("M_Tile");
        Material tileWorn = Load("M_TileWorn");
        Material plaster = Load("M_Plaster");
        Material concrete = Load("M_Concrete");
        Material metal = Load("M_Metal");
        Material wood = Load("M_Wood");
        if (tile == null || tileWorn == null || plaster == null || concrete == null || metal == null || wood == null)
        {
            Debug.LogError("GreyboxMaterialPass: a material is missing in " + MatFolder);
            return;
        }

        int changed = 0;
        int skipped = 0;

        foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            // Leave the art prefabs alone (they already have real materials).
            if (PrefabUtility.IsPartOfPrefabInstance(r.gameObject)) continue;
            // Only touch surfaces that still have a default grey material.
            if (!IsGrey(r.sharedMaterial)) continue;

            string n = r.gameObject.name;
            Material pick = null;

            if (n.Contains("Floor")) pick = (n.StartsWith("Thr") || n.StartsWith("Con_")) ? tileWorn : tile;
            else if (n.Contains("Ceiling")) pick = concrete;
            else if (n.Contains("Pillar")) pick = concrete;
            else if (n.Contains("Desk") || n.Contains("Reception") || n.Contains("Register")) pick = wood;
            else if (n.StartsWith("Cab_") || n.StartsWith("Rc") || n.Contains("slab") || n.Contains("Door")) pick = metal;
            else if (n.Contains("Wall") || n.Contains("Lintel") || n.Contains("Front") || n.Contains("Frame")
                     || n.StartsWith("Hub_") || n.StartsWith("Ves_") || n.StartsWith("Hall_") || n.StartsWith("Med_")) pick = plaster;

            if (pick == null)
            {
                Debug.Log("GreyboxMaterialPass: no rule for '" + n + "', left grey.", r.gameObject);
                skipped++;
                continue;
            }

            Undo.RecordObject(r, "Apply Greybox Materials");
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = pick;
            r.sharedMaterials = mats;
            changed++;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("GreyboxMaterialPass: changed " + changed + " surfaces, left " + skipped + " grey. Ctrl+Z to undo, Ctrl+S to keep.");
    }

    static Material Load(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(MatFolder + name + ".mat");
    }

    static bool IsGrey(Material m)
    {
        if (m == null) return true;
        return m.name == "ProBuilderDefault" || m.name == "Lit" || m.name == "Default-Material" || m.name == "M_Grey";
    }
}
#endif
