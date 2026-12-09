#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only. Menu: Tools > Hollowmere > Set Up Demo Audio
// Hooks the sounds that already exist in Assets/Audio into the OPEN Level_Demo scene.
// It only fills EMPTY slots, so anything already set by hand is kept:
//   C1-Trigger-Zone / C3-Trigger-Zone AudioSources -> c1_medical_exit / c3_cal_voice ("Cal?")
//   Room tone loops (new, under DemoAudio_Auto): buzz in the Medical Room, hum in Corridor and Hub
//   Every Door: open / close / locked clips (+ an AudioSource if it has none)
//   PowerEvent clunk -> fuse_clunk, played from the fuse box
//   OpeningSequence creak / snap / thud -> strap_creak / strap_snap / body_thud on the Cradle
//   FootstepPlayer clips -> step_01..04 (only if it has none)
// Running it again rebuilds DemoAudio_Auto and never doubles anything. Ctrl+Z undoes it.
public static class DemoAudioSetup
{
    const string A = "Assets/Audio/";

    [MenuItem("Tools/Hollowmere/Set Up Demo Audio")]
    static void Run()
    {
        Undo.SetCurrentGroupName("Set Up Demo Audio");
        int group = Undo.GetCurrentGroup();
        var report = new List<string>();

        // 1. Story one-shots on the existing trigger zones
        SetTriggerClip("C1-Trigger-Zone", Clip("Ambience/c1_medical_exit.wav"), 0.6f, report);
        SetTriggerClip("C3-Trigger-Zone", Clip("Ambience/c3_cal_voice.wav"), 0.5f, report);   // half 3D: sounds close behind you

        // 2. Room tone loops
        GameObject old = GameObject.Find("DemoAudio_Auto");
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject root = new GameObject("DemoAudio_Auto");
        Undo.RegisterCreatedObjectUndo(root, "Audio root");

        Loop(root, "Medical_Buzz", Find("Medical_AmberLamp"), Clip("Ambience/electrical_buzz.wav"), 0.35f, 10f, report);
        Loop(root, "Corridor_Hum", ActiveFloor("Cor_Floor"), Clip("Ambience/room_hum.wav"), 0.4f, 14f, report);
        Loop(root, "Hub_Hum", ActiveFloor("Hub_Floor"), Clip("Ambience/room_hum.wav"), 0.3f, 18f, report);

        // 3. Doors
        AudioClip open = Clip("SFX/door_open.mp3"), close = Clip("SFX/door_close.mp3"), locked = Clip("SFX/door_locked.mp3");
        foreach (Door d in Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(d, "Door audio");
            if (d.audioSource == null)
            {
                d.audioSource = d.GetComponent<AudioSource>();
                if (d.audioSource == null) d.audioSource = Source(d.gameObject, null, 1f, 12f, false, false);
            }
            if (d.openClip == null) d.openClip = open;
            if (d.closeClip == null) d.closeClip = close;
            if (d.lockedClip == null) d.lockedClip = locked;
            Mark(d);
            report.Add("Door audio: " + d.name);
        }

        // 4. Fuse clunk
        foreach (PowerEvent p in Object.FindObjectsByType<PowerEvent>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (p.clunk != null) continue;
            GameObject at = Find("Fuse box");
            if (at == null) at = p.gameObject;
            Undo.RecordObject(p, "Fuse clunk");
            p.clunk = Source(at, Clip("SFX/fuse_clunk.wav"), 1f, 15f, false, false);
            Mark(p);
            report.Add("Fuse clunk on " + at.name);
        }

        // 5. Opening sequence (strap creak, snap, fall)
        GameObject cradle = Find("Cradle");
        foreach (OpeningSequence o in Object.FindObjectsByType<OpeningSequence>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            GameObject at = cradle != null ? cradle : o.gameObject;
            Undo.RecordObject(o, "Opening audio");
            if (o.creakSound == null) o.creakSound = Source(at, Clip("SFX/strap_creak.wav"), 0.8f, 8f, false, false);
            if (o.snapSound == null) o.snapSound = Source(at, Clip("SFX/strap_snap.wav"), 1f, 8f, false, false);
            if (o.thudSound == null) o.thudSound = Source(at, Clip("SFX/body_thud.wav"), 1f, 8f, false, false);
            Mark(o);
            report.Add("Opening sounds on " + at.name);
        }

        // 6. Footsteps
        foreach (FootstepPlayer f in Object.FindObjectsByType<FootstepPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(f, "Footsteps");
            if (f.clips == null || f.clips.Length == 0)
            {
                f.clips = new[] { Clip("Footsteps/step_01.mp3"), Clip("Footsteps/step_02.mp3"), Clip("Footsteps/step_03.mp3"), Clip("Footsteps/step_04.mp3") };
                report.Add("Footstep clips on " + f.name);
            }
            if (f.source == null) f.source = f.GetComponent<AudioSource>();
            Mark(f);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("DemoAudioSetup done:\n- " + string.Join("\n- ", report) + "\nCtrl+Z to undo, Ctrl+S to keep.");
    }

    // Menu: Tools > Hollowmere > Hook Voice Lines
    // Run AFTER Split Selected Voice Clip on Assets/Audio/Voice/Lines.mp3.
    // Line_01 = "Cal?" (C-3) -> the C3-Trigger-Zone AudioSource.
    // Line_02 and later = Warden lines -> a WardenVoice on the Warden (3D AudioSource added if needed).
    [MenuItem("Tools/Hollowmere/Hook Voice Lines")]
    static void HookVoice()
    {
        string dir = "Assets/Audio/Voice/Lines";
        string[] guids = AssetDatabase.FindAssets("t:AudioClip Line_", new[] { dir });
        var paths = new List<string>();
        foreach (string g in guids) paths.Add(AssetDatabase.GUIDToAssetPath(g));
        paths.Sort();
        if (paths.Count < 2) { Debug.LogError("Hook Voice Lines: split Assets/Audio/Voice/Lines.mp3 first (Tools > Hollowmere > Split Selected Voice Clip)."); return; }

        Undo.SetCurrentGroupName("Hook Voice Lines");
        int group = Undo.GetCurrentGroup();

        GameObject c3 = Find("C3-Trigger-Zone");
        if (c3 != null && c3.GetComponent<AudioSource>() != null)
        {
            AudioSource s = c3.GetComponent<AudioSource>();
            Undo.RecordObject(s, "C-3 voice");
            s.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(paths[0]);
            s.playOnAwake = false;
            s.loop = false;
            s.spatialBlend = 0.5f;
        }
        else Debug.LogWarning("Hook Voice Lines: C3-Trigger-Zone or its AudioSource not found.");

        GameObject warden = Find("Warden");
        if (warden != null)
        {
            AudioSource src = warden.GetComponent<AudioSource>();
            if (src == null) src = Source(warden, null, 1f, 25f, false, false);
            Undo.RecordObject(src, "Warden voice");
            src.spatialBlend = 1f;
            src.maxDistance = 25f;
            WardenVoice v = warden.GetComponent<WardenVoice>();
            if (v == null) v = Undo.AddComponent<WardenVoice>(warden);
            Undo.RecordObject(v, "Warden lines");
            var clips = new List<AudioClip>();
            for (int i = 1; i < paths.Count; i++) clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(paths[i]));
            v.lines = clips.ToArray();
            v.enabled = false;   // silent until the fuse
            Mark(v);

            // Visible wiring: PowerEvent > On Restored > WardenVoice.enabled = true
            foreach (PowerEvent p in Object.FindObjectsByType<PowerEvent>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool already = false;
                for (int i = 0; i < p.onRestored.GetPersistentEventCount(); i++)
                    if (p.onRestored.GetPersistentTarget(i) == v && p.onRestored.GetPersistentMethodName(i) == "set_enabled") already = true;
                if (already) continue;
                Undo.RecordObject(p, "Wire Warden voice");
                var setEnabled = (UnityEngine.Events.UnityAction<bool>)System.Delegate.CreateDelegate(
                    typeof(UnityEngine.Events.UnityAction<bool>), v, "set_enabled");
                UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(p.onRestored, setEnabled, true);
                Mark(p);
                Debug.Log("Hook Voice Lines: PowerEvent > On Restored now switches on WardenVoice.");
            }
        }
        else Debug.LogWarning("Hook Voice Lines: Warden not found.");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Hook Voice Lines: Cal? = " + System.IO.Path.GetFileName(paths[0]) + ", Warden lines = " + (paths.Count - 1) + ". Ctrl+S to keep.");
    }

    static void SetTriggerClip(string objectName, AudioClip clip, float spatial, List<string> report)
    {
        GameObject go = Find(objectName);
        if (go == null || clip == null) return;
        AudioSource s = go.GetComponent<AudioSource>();
        if (s == null) return;
        Undo.RecordObject(s, "Trigger clip");
        if (s.clip == null) s.clip = clip;
        s.playOnAwake = false;
        s.spatialBlend = spatial;
        report.Add(objectName + " -> " + s.clip.name);
    }

    static void Loop(GameObject root, string name, GameObject at, AudioClip clip, float volume, float maxDistance, List<string> report)
    {
        if (at == null || clip == null) return;
        GameObject go = new GameObject(name);
        go.transform.SetParent(root.transform);
        Renderer r = at.GetComponent<Renderer>();
        go.transform.position = r != null ? r.bounds.center + Vector3.up * 2f : at.transform.position;
        AudioSource s = go.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = true;
        s.volume = volume;
        s.spatialBlend = 1f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 1f;
        s.maxDistance = maxDistance;
        report.Add(name + " (" + clip.name + ")");
    }

    static AudioSource Source(GameObject go, AudioClip clip, float volume, float maxDistance, bool loop, bool playOnAwake)
    {
        AudioSource s = Undo.AddComponent<AudioSource>(go);
        s.clip = clip;
        s.volume = volume;
        s.loop = loop;
        s.playOnAwake = playOnAwake;
        s.spatialBlend = 1f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.maxDistance = maxDistance;
        return s;
    }

    static AudioClip Clip(string path)
    {
        AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(A + path);
        if (c == null) Debug.LogWarning("DemoAudioSetup: missing " + A + path);
        return c;
    }

    static GameObject Find(string name)
    {
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go.name == name && go.scene.IsValid()) return go;
        return null;
    }

    static GameObject ActiveFloor(string name)
    {
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            if (go.name == name && go.activeInHierarchy) return go;
        return null;
    }

    // Needed so changes on prefab instances (the Player) are saved with the scene.
    static void Mark(Object o)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }
}
#endif
