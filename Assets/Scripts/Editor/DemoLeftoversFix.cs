#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only. Menu: Tools > Hollowmere > Fix Demo Leftovers   (run with Level_Demo open, then Ctrl+S)
// 1. Switches off the old Phase 1 test pickups under "--- PHASE 1 INTERACTABLES ---" that do nothing in the demo:
//    PF_Tape_Instance (just before the Treatment door) and PF_Document_Instance_1 / _2 (behind the Records door
//    and in the Treatment threshold). The bible has no tapes in the demo. They are only unticked, not deleted,
//    so you can tick them back on. The hiding spot is left on.
// 2. Moves the R-14 drawer (with Doc_R14 inside it) out of the wall into the east corridor on the way to the fuse:
//    standing on the corridor floor, backed against the corridor's south wall, near the alcove end.
// Ctrl+Z undoes it.
public static class DemoLeftoversFix
{
    [MenuItem("Tools/Hollowmere/Fix Demo Leftovers")]
    static void Run()
    {
        Undo.SetCurrentGroupName("Fix Demo Leftovers");
        int group = Undo.GetCurrentGroup();

        foreach (string n in new[] { "PF_Tape_Instance", "PF_Document_Instance_1", "PF_Document_Instance_2" })
        {
            GameObject go = Find(n);
            if (go == null || !go.activeSelf) continue;
            Undo.RecordObject(go, "Untick leftover");
            go.SetActive(false);
            Debug.Log("Fix Demo Leftovers: unticked " + n);
        }

        GameObject drawer = Find("R-14 drawer");
        GameObject floor = Find("Con_E_Floor");
        GameObject wall = Find("Con_E_Wall_S");
        if (drawer == null || floor == null || wall == null)
            Debug.LogWarning("Fix Demo Leftovers: R-14 drawer, Con_E_Floor or Con_E_Wall_S not found, drawer not moved.");
        else
        {
            Bounds f = BoundsOf(floor), w = BoundsOf(wall);
            Undo.RecordObject(drawer.transform, "Move R-14 drawer");

            // 1. stand it near the alcove end of the corridor
            Bounds d = BoundsOf(drawer);
            Vector3 p = drawer.transform.position;
            p.x += (f.max.x - 1.0f - d.extents.x) - d.center.x;
            // 2. back it against the wall face that looks into the corridor
            if (w.center.z > f.center.z) p.z += (w.min.z - 0.03f) - d.max.z;
            else p.z += (w.max.z + 0.03f) - d.min.z;
            // 3. sit it on the floor
            p.y += f.max.y - d.min.y;
            drawer.transform.position = p;

            Debug.Log("Fix Demo Leftovers: R-14 drawer moved to " + drawer.transform.position +
                      ". If its front faces the wall, set Rotation Y to 180 in the Inspector.");
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    static Bounds BoundsOf(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.5f);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    static GameObject Find(string name)
    {
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go.name == name && go.scene.IsValid()) return go;
        return null;
    }
}
#endif
