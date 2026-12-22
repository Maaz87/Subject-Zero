using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Changes scene with a fade, puts the player at a SpawnPoint (or a saved position) and carries the
/// flashlight state across. Put it on the GameSystems prefab (next to ScreenFader).
/// Every scene to load must be in File > Build Profiles.
/// </summary>
public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }

    public float fadeSeconds = 0.8f;

    bool loading;

    void Awake()
    {
        Instance = this;
    }

    public void Load(string sceneName, string spawnId)
    {
        if (!loading) StartCoroutine(Run(sceneName, spawnId, false, Vector3.zero, 0f));
    }

    public void LoadAt(string sceneName, Vector3 position, float yaw)
    {
        if (!loading) StartCoroutine(Run(sceneName, null, true, position, yaw));
    }

    IEnumerator Run(string sceneName, string spawnId, bool useExact, Vector3 exactPos, float exactYaw)
    {
        loading = true;
        PlayerSnapshot carried = SaveSystem.CapturePlayer();     // null if there is no player (e.g. in the menu)

        var fader = ScreenFader.Instance;
        if (fader != null)
        {
            fader.FadeTo(1f, fadeSeconds);
            yield return new WaitForSeconds(fadeSeconds + 0.1f);
        }

        var op = SceneManager.LoadSceneAsync(sceneName);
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
        }

        SaveSystem.ApplyPlayer(carried != null ? carried : SaveSystem.TakePending());

        // autosave on arriving in a new wing (not when this load came from a save)
        if (player != null && !useExact) { yield return null; SaveSystem.Save("arrive_" + sceneName); }

        if (fader != null) fader.FadeTo(0f, fadeSeconds);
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
