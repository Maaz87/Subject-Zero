#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

// Editor-only. Menu: Tools > Hollowmere > Set Up Checkpoints
// Sets the demo's checkpoints up the way horror games usually do (save at the start of each new area
// and right after the big story event, so getting caught never makes you redo a puzzle):
//   Checkpoint_Hub       walk-in, Hub entrance          (id hub-1, already in the scene)
//   Checkpoint_Records   walk-in, Records entrance      (id record-1, already in the scene)
//   Checkpoint_Power     NEW: saves the moment the fuse is in, wired visibly as
//                        PowerEvent > On Restored > Checkpoint_Power.SaveNow
//   Checkpoint_Treatment walk-in, before the Treatment door (id renamed treatment-1)
// It also makes loading a post-fuse save put the world back, as visible rows on
// ApplyOnLoad > When Power Restored: PowerEvent.RestoreInstant, Warden.UnlockFullPatrol, WardenVoice.enabled.
// Everything it adds is a normal component / event row you can see and edit. Ctrl+Z undoes it.
public static class CheckpointSetup
{
    [MenuItem("Tools/Hollowmere/Set Up Checkpoints")]
    static void Run()
    {
        Undo.SetCurrentGroupName("Set Up Checkpoints");
        int group = Undo.GetCurrentGroup();

        // Fix the treatment checkpoint id (it was "hubb-1")
        GameObject treat = Find("Checkpoint_Treatment");
        if (treat != null && treat.GetComponent<Checkpoint>() != null)
        {
            Checkpoint c = treat.GetComponent<Checkpoint>();
            Undo.RecordObject(c, "Checkpoint id");
            c.id = "treatment-1";
        }

        PowerEvent power = Object.FindFirstObjectByType<PowerEvent>(FindObjectsInactive.Include);
        GameObject fuseBox = Find("Fuse box");

        // New post-fuse checkpoint (its collider is off: it saves from the event, not by walking in)
        GameObject cpGo = Find("Checkpoint_Power");
        if (cpGo == null)
        {
            cpGo = new GameObject("Checkpoint_Power");
            Undo.RegisterCreatedObjectUndo(cpGo, "Checkpoint_Power");
            Transform parent = treat != null ? treat.transform.parent : null;
            if (parent != null) cpGo.transform.SetParent(parent);
            if (fuseBox != null) cpGo.transform.position = fuseBox.transform.position;
            BoxCollider bc = cpGo.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.enabled = false;
            Checkpoint cp = cpGo.AddComponent<Checkpoint>();
            cp.id = "power-1";
        }
        Checkpoint powerCp = cpGo.GetComponent<Checkpoint>();

        if (power != null && powerCp != null && !HasCall(power.onRestored, powerCp, "SaveNow"))
        {
            Undo.RecordObject(power, "Wire checkpoint");
            UnityEventTools.AddPersistentListener(power.onRestored, new UnityAction(powerCp.SaveNow));
        }

        // Loading a save made after the fuse: put the world back
        ApplyOnLoad apply = Object.FindFirstObjectByType<ApplyOnLoad>(FindObjectsInactive.Include);
        if (apply != null)
        {
            Undo.RecordObject(apply, "ApplyOnLoad rows");
            if (power != null && !HasCall(apply.whenPowerRestored, power, "RestoreInstant"))
                UnityEventTools.AddPersistentListener(apply.whenPowerRestored, new UnityAction(power.RestoreInstant));

            WardenAI warden = Object.FindFirstObjectByType<WardenAI>(FindObjectsInactive.Include);
            if (warden != null && !HasCall(apply.whenPowerRestored, warden, "UnlockFullPatrol"))
                UnityEventTools.AddPersistentListener(apply.whenPowerRestored, new UnityAction(warden.UnlockFullPatrol));

            WardenVoice voice = Object.FindFirstObjectByType<WardenVoice>(FindObjectsInactive.Include);
            if (voice != null && !HasCall(apply.whenPowerRestored, voice, "set_enabled"))
            {
                var setEnabled = (UnityAction<bool>)System.Delegate.CreateDelegate(typeof(UnityAction<bool>), voice, "set_enabled");
                UnityEventTools.AddBoolPersistentListener(apply.whenPowerRestored, setEnabled, true);
            }
        }
        else Debug.LogWarning("Set Up Checkpoints: no ApplyOnLoad in the scene.");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Set Up Checkpoints: hub-1, record-1, power-1 (on fuse), treatment-1. ApplyOnLoad restores power, Warden and his voice. Ctrl+S to keep.");
    }

    static bool HasCall(UnityEventBase e, Object target, string method)
    {
        for (int i = 0; i < e.GetPersistentEventCount(); i++)
            if (e.GetPersistentTarget(i) == target && e.GetPersistentMethodName(i) == method) return true;
        return false;
    }

    static GameObject Find(string name)
    {
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go.name == name && go.scene.IsValid()) return go;
        return null;
    }
}
#endif
