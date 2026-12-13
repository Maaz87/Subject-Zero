using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Starts the systems added in the systems pass, once, in any scene: play time, objectives, the new HUD,
/// the journal, settings that apply to the world (field of view, brightness, subtitle size), the map fog,
/// and the main menu's Load Game / Extras / Options. Nothing has to be placed in a scene.
/// </summary>
public class SZRuntime : MonoBehaviour
{
    public static SZRuntime Instance { get; private set; }
    Volume brightness;
    ColorAdjustments exposure;
    float subtitleBase = -1f;
    float revealTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Instance != null) return;
        var go = new GameObject("SZ Systems");
        DontDestroyOnLoad(go);
        go.AddComponent<GameSession>();
        go.AddComponent<ObjectiveTracker>();
        go.AddComponent<GameHUD>();
        go.AddComponent<GameMenu>();
        Instance = go.AddComponent<SZRuntime>();
    }

    void Awake()
    {
        SceneManager.sceneLoaded += OnLoaded;
        BuildBrightnessVolume();
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy() { SceneManager.sceneLoaded -= OnLoaded; }

    void OnLoaded(Scene s, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        subtitleBase = -1f;
        HeldItem.Reset();
        ApplySettingsNow();
        if (s.name == "MainMenu") MainMenuExtras.Install();
    }

    void BuildBrightnessVolume()
    {
        var go = new GameObject("SZ Brightness");
        go.transform.SetParent(transform, false);
        brightness = go.AddComponent<Volume>();
        brightness.isGlobal = true;
        brightness.priority = 500f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        exposure = profile.Add<ColorAdjustments>(true);
        foreach (var p in exposure.parameters) p.overrideState = false;
        exposure.postExposure.overrideState = true;
        brightness.sharedProfile = profile;
    }

    /// <summary>Applies the options that act on the world. The options screen calls it after every change.</summary>
    public static void ApplySettingsNow()
    {
        SubjectZeroSettings.ApplyAll();
        var cam = PlayerCamera.Get();
        if (cam != null) cam.fieldOfView = SubjectZeroSettings.FieldOfView;
        if (Instance != null && Instance.exposure != null)
        {
            float ev = SubjectZeroSettings.ExposureOffset;
            Instance.exposure.postExposure.value = ev;
            Instance.brightness.enabled = Mathf.Abs(ev) > 0.01f;
        }
    }

    void Update()
    {
        // subtitle size
        var sd = SubtitleDisplay.Instance;
        if (sd != null && sd.subtitleText != null)
        {
            if (subtitleBase < 0f) subtitleBase = sd.subtitleText.fontSize;
            sd.subtitleText.fontSize = subtitleBase * SubjectZeroSettings.SubtitleScale;
        }
        // reveal the map around the player a few times a second
        revealTimer -= Time.unscaledDeltaTime;
        if (revealTimer <= 0f && GameSession.InGameplay) { revealTimer = 0.25f; MapView.RevealAroundPlayer(); }
    }
}
