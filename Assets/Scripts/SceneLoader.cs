using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Changes scene with a fade, puts the player at a SpawnPoint (or a saved position) and carries the
/// flashlight state across. Put it on the GameSystems prefab (next to ScreenFader).
/// Every scene to load must be in File > Build Profiles.
/// No-fade crossing (the Ward shutter): Preload() starts loading the next wing in the background, then
/// LoadSeamless() swaps it in without a fade and puts the player at the matching spot, facing the same way.
/// </summary>
public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }

    /// <summary>Set during a no-fade crossing (for example "hub_shutter"), so the new scene can react (ArrivalCue).</summary>
    public static string ArrivedVia { get; private set; } = "";

    public float fadeSeconds = 0.8f;

    bool loading;
    AsyncOperation pendingOp;
    string pendingScene;

    void Awake()
    {
        Instance = this;
    }

    public void Load(string sceneName, string spawnId)
    {
        if (!loading) StartCoroutine(Run(sceneName, spawnId, false, Vector3.zero, 0f, true, 0f, ""));
    }

    public void LoadAt(string sceneName, Vector3 position, float yaw)
    {
        if (!loading) StartCoroutine(Run(sceneName, null, true, position, yaw, true, 0f, ""));
    }

    /// <summary>Start loading a scene in the background without switching to it yet.</summary>
    public void Preload(string sceneName)
    {
        if (loading || pendingOp != null) return;
        pendingScene = sceneName;
        pendingOp = SceneManager.LoadSceneAsync(sceneName);
        if (pendingOp != null) pendingOp.allowSceneActivation = false;
    }

    /// <summary>Switch to a scene with no fade and place the player exactly (position, yaw, pitch). Autosaves on arrival.</summary>
    public void LoadSeamless(string sceneName, Vector3 position, float yaw, float pitch, string via)
    {
        if (!loading) StartCoroutine(Run(sceneName, null, true, position, yaw, false, pitch, via));
    }

    IEnumerator Run(string sceneName, string spawnId, bool useExact, Vector3 exactPos, float exactYaw, bool fade, float pitch, string via)
    {
        loading = true;
        bool seamless = !fade;
        PlayerSnapshot carried = SaveSystem.CapturePlayer();     // null if there is no player (e.g. in the menu)

        var fader = ScreenFader.Instance;
        if (fade && fader != null)
        {
            fader.FadeTo(1f, fadeSeconds);
            yield return new WaitForSeconds(fadeSeconds + 0.1f);
        }

        AsyncOperation op;
        if (pendingOp != null && pendingScene == sceneName) op = pendingOp;
        else
        {
            if (pendingOp != null)
            {
                // a different scene was preloaded (the player walked away from the shutter): let it finish, then load the right one
                pendingOp.allowSceneActivation = true;
                while (!pendingOp.isDone) yield return null;
            }
            op = SceneManager.LoadSceneAsync(sceneName);
        }
        pendingOp = null; pendingScene = null;

        ArrivedVia = via ?? "";
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;
        yield return null;                                       // let Awake and Start run in the new scene

        var player = FindFirstObjectByType<PlayerMove>();
        if (player != null)
        {
            Vector3 pos = player.transform.position;
            float yaw = player.transform.eulerAngles.y;

            if (useExact) { pos = exactPos; yaw = exactYaw; }
            else if (!string.IsNullOrEmpty(spawnId))
            {
                var sp = SpawnPoint.Find(spawnId);
                if (sp != null) { pos = sp.transform.position; yaw = sp.transform.eulerAngles.y; }
                else Debug.LogWarning("SceneLoader: no SpawnPoint with id '" + spawnId + "' in " + sceneName);
            }
            Teleport(player.transform, pos, yaw);
            if (seamless)
            {
                var look = FindFirstObjectByType<PlayerLook>();
                if (look != null) look.Pitch = pitch;
            }
        }

        SaveSystem.ApplyPlayer(carried != null ? carried : SaveSystem.TakePending());

        // autosave on arriving in a new wing (not when this load came from a save)
        if (player != null && (!useExact || seamless)) { yield return null; SaveSystem.Save("arrive_" + sceneName); }

        if (fade && fader != null) fader.FadeTo(0f, fadeSeconds);
        yield return null;
        ArrivedVia = "";
        loading = false;
    }

    static void Teleport(Transform player, Vector3 pos, float yaw)
    {
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.position = pos;
        player.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (cc != null) cc.enabled = true;
    }
}
