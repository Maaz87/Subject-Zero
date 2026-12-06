using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class AddPrefabAsChildWindow : EditorWindow
{
    enum TileMode { None, Line, Grid }

    GameObject prefab;
    TileMode tileMode = TileMode.None;
    bool alignLongAxis = true;
    bool hideGreyboxRenderer = false;

    [MenuItem("Tools/Hollowmere/Add Prefab As Child")]
    static void Open()
    {
        GetWindow<AddPrefabAsChildWindow>("Add Prefab As Child");
    }

    void OnSelectionChange()
    {
        Repaint();
    }

    void OnGUI()
    {
        EditorGUILayout.HelpBox("1) Hierarchy mein greybox object select karo. 2) Prefab neeche drag karo. 3) Button dabao. Greybox kuch remove nahi hota.", MessageType.Info);
        prefab = (GameObject)EditorGUILayout.ObjectField("Prefab", prefab, typeof(GameObject), false);
        tileMode = (TileMode)EditorGUILayout.EnumPopup("Tile mode", tileMode);
        alignLongAxis = EditorGUILayout.Toggle("Align to long axis", alignLongAxis);
        hideGreyboxRenderer = EditorGUILayout.Toggle("Hide greybox renderer", hideGreyboxRenderer);
        Transform[] selected = Selection.GetTransforms(SelectionMode.Editable | SelectionMode.ExcludePrefab);
        GUI.enabled = prefab != null && selected.Length > 0;
        if (GUILayout.Button("Add as child to selected (" + selected.Length + ")")) Apply(selected);
        GUI.enabled = true;
    }

    static bool GetBounds(GameObject go, out Bounds b)
    {
        b = new Bounds(go.transform.position, Vector3.zero);
        bool found = false;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (!found) { b = r.bounds; found = true; }
            else b.Encapsulate(r.bounds);
        }
        return found;
    }

    GameObject Spawn(Transform parent, Vector3 pos, Quaternion rot)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        Undo.RegisterCreatedObjectUndo(go, "Add Prefab As Child");
        go.transform.position = pos;
        go.transform.rotation = rot;
        return go;
    }

    void Apply(Transform[] targets)
    {
        int added = 0;
        foreach (Transform t in targets)
        {
            Renderer own = t.GetComponent<Renderer>();
            Bounds tb;
            if (own != null) tb = own.bounds;
            else if (!GetBounds(t.gameObject, out tb))
            {
                Debug.LogWarning("No renderer found on " + t.name);
                continue;
            }

            Vector3 spawnPos = t.position;
            GameObject first = Spawn(t, spawnPos, Quaternion.identity);
            Bounds cb;
            if (!GetBounds(first, out cb))
            {
                Undo.DestroyObjectImmediate(first);
                Debug.LogWarning("Prefab has no renderer");
                continue;
            }

            Quaternion rot = Quaternion.identity;
            if (alignLongAxis && tileMode != TileMode.Grid)
            {
                bool targetLongX = tb.size.x >= tb.size.z;
                bool childLongX = cb.size.x >= cb.size.z;
                if (targetLongX != childLongX)
                {
                    rot = Quaternion.Euler(0f, 90f, 0f);
                    first.transform.rotation = rot;
                    GetBounds(first, out cb);
                }
            }

            int nx = 1;
            int nz = 1;
            if (tileMode == TileMode.Line)
            {
                if (tb.size.x >= tb.size.z) nx = Mathf.Max(1, Mathf.RoundToInt(tb.size.x / cb.size.x));
                else nz = Mathf.Max(1, Mathf.RoundToInt(tb.size.z / cb.size.z));
            }
            else if (tileMode == TileMode.Grid)
            {
                nx = Mathf.Max(1, Mathf.RoundToInt(tb.size.x / cb.size.x));
                nz = Mathf.Max(1, Mathf.RoundToInt(tb.size.z / cb.size.z));
            }

            for (int i = 0; i < nx; i++)
            {
                for (int j = 0; j < nz; j++)
                {
                    float minX = nx == 1 ? tb.center.x - cb.size.x / 2f : tb.min.x + i * cb.size.x;
                    float minZ = nz == 1 ? tb.center.z - cb.size.z / 2f : tb.min.z + j * cb.size.z;
                    Vector3 desiredMin = new Vector3(minX, tb.min.y, minZ);
                    Vector3 pos = spawnPos + (desiredMin - cb.min);
                    GameObject piece = (i == 0 && j == 0) ? first : Spawn(t, spawnPos, rot);
                    piece.transform.rotation = rot;
                    piece.transform.position = pos;
                    added++;
                }
            }

            if (hideGreyboxRenderer && own != null)
            {
                Undo.RecordObject(own, "Hide greybox");
                own.enabled = false;
            }
            EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
        }
        Debug.Log("Added " + added + " prefab(s) as children.");
    }
}