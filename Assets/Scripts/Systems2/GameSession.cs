using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Play time and "visited" flags. Lives on the persistent SZ Systems object (made by SZRuntime).
/// A scene counts as gameplay when it has a PlayerMove.
/// </summary>
public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }
    public static float PlayTime;                        // seconds of real play, saved
    public static bool InGameplay => Instance != null && Instance.player != null;

    PlayerMove player;

    void Awake() { Instance = this; SceneManager.sceneLoaded += OnLoaded; }
    void OnDestroy() { SceneManager.sceneLoaded -= OnLoaded; }

    void OnLoaded(Scene s, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        player = null;
    }

    void Update()
    {
        if (player == null) player = FindFirstObjectByType<PlayerMove>();
        if (player == null) return;
        var gs = GameState.Instance;
        if (gs != null) gs.MarkCollected(WorldState.Visited(SceneManager.GetActiveScene().name));
        if (Time.timeScale > 0f) PlayTime += Time.unscaledDeltaTime;

        // quicksave / quickload
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null || Time.timeScale == 0f || PlayerState.UIOpen) return;
        if (kb.f5Key.wasPressedThisFrame)
        {
            bool ok = SaveSystem.SaveTo(SaveSystem.Quick, "quicksave");
            if (HUDPanel.Instance != null) HUDPanel.Instance.ShowNotice(ok ? "Quicksaved" : "Could not save");
        }
        else if (kb.f9Key.wasPressedThisFrame && SaveSystem.Exists(SaveSystem.Quick))
            SaveSystem.Load(SaveSystem.Quick);
    }

    public static string FormatTime(float seconds)
    {
        int s = Mathf.FloorToInt(seconds);
        return string.Format("{0}:{1:00}:{2:00}", s / 3600, (s / 60) % 60, s % 60);
    }

    /// <summary>Readable wing names for menus and save slots.</summary>
    public static string WingName(string scene)
    {
        switch (scene)
        {
            case "Level_Demo": return "The Hub";
            case "Ward": return "Ward C";
            case "Staff": return "Staff Wing";
            case "Doctor": return "Dr. Vance's Office";
            case "Basement": return "Basement";
            case "Treatment": return "Treatment Wing";
            case "Procedure": return "Procedure Wing";
            default: return scene;
        }
    }
}
