using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

// TEMPORARY helper (chunk 5): checks every scene in the build list.
public static class SZAudit
{
    public static void Run()
    {
        var lines = new List<string>();
        var build = new List<string>();
        foreach (var s in EditorBuildSettings.scenes) if (s.enabled) build.Add(Path.GetFileNameWithoutExtension(s.path));
        var spawns = new Dictionary<string, HashSet<string>>();
        var exits = new List<(string from, string obj, string to, string spawn)>();
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (!s.enabled) continue;
            var scene = EditorSceneManager.OpenScene(s.path);
            string sn = scene.name;
            spawns[sn] = new HashSet<string>();
            foreach (var sp in Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None)) spawns[sn].Add(sp.id);
            foreach (var ex in Object.FindObjectsByType<SceneExit>(FindObjectsInactive.Include, FindObjectsSortMode.None)) exits.Add((sn, ex.name, ex.sceneName, ex.spawnId));
            int missing = 0, broken = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                int m = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                if (m > 0) { missing += m; lines.Add($"MISSING SCRIPT {sn}: {PathOf(go.transform)}"); }
                foreach (var mb in go.GetComponents<MonoBehaviour>())
                {
                    if (mb == null) continue;
                    var so = new SerializedObject(mb);
                    var it = so.GetIterator();
                    while (it.NextVisible(true))
                    {
                        if (it.propertyType != SerializedPropertyType.Generic || !it.type.Contains("Event")) continue;
                        var calls = it.FindPropertyRelative("m_PersistentCalls.m_Calls");
                        if (calls == null) continue;
                        for (int i = 0; i < calls.arraySize; i++)
                        {
                            var c = calls.GetArrayElementAtIndex(i);
                            var target = c.FindPropertyRelative("m_Target").objectReferenceValue;
                            var method = c.FindPropertyRelative("m_MethodName").stringValue;
                            if (target == null || string.IsNullOrEmpty(method)) { broken++; lines.Add($"BROKEN EVENT {sn}: {PathOf(go.transform)} {mb.GetType().Name}.{it.name} -> {method}"); }
                        }
                    }
                }
            }
            lines.Add($"SCENE {sn}: missing scripts {missing}, broken event calls {broken}");
        }
        foreach (var e in exits)
        {
            if (!build.Contains(e.to)) { lines.Add($"EXIT TO MISSING SCENE {e.from}: {e.obj} -> {e.to}"); continue; }
            if (!string.IsNullOrEmpty(e.spawn) && spawns.ContainsKey(e.to) && !spawns[e.to].Contains(e.spawn)) lines.Add($"EXIT TO MISSING SPAWN {e.from}: {e.obj} -> {e.to}/{e.spawn}");
            else lines.Add($"exit ok {e.from}: {e.obj} -> {e.to}/{e.spawn}");
        }
        File.WriteAllLines("C:/Users/Levi/AppData/Local/Temp/claude/s/469698779135/scratchpad/audit.txt", lines);
        Debug.Log("AUDIT done " + lines.Count);
    }

    static string PathOf(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
}
