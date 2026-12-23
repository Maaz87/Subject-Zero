using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// The evidence-tape intro (scene IntroTape, between New Game and the wake-up). Plays the VideoPlayer next to it full
/// screen with its sound, then loads Next Scene. Space, Enter, Esc or a click skips it once Skip After has passed.
/// The film itself (VHS look, stamps, narration, title) is edited outside Unity: Blender/sz_vhs.py.
/// </summary>
[RequireComponent(typeof(VideoPlayer))]
public class IntroTapePlayer : MonoBehaviour
{
    public string nextScene = "Level_Demo";
    public float skipAfter = 0.6f;
    [Tooltip("Shown at the bottom right while the tape plays.")]
    public string skipHint = "[Space]  Skip";

    VideoPlayer video;
    float t;
    bool leaving;
    GUIStyle style;

    void Awake()
    {
        video = GetComponent<VideoPlayer>();
        video.loopPointReached += _ => Leave();
        Cursor.visible = false; Cursor.lockState = CursorLockMode.Locked;
        if (video.audioOutputMode == VideoAudioOutputMode.AudioSource && video.GetTargetAudioSource(0) != null)
            video.GetTargetAudioSource(0).volume = Mathf.Clamp01(SubjectZeroSettings.Master / 100f);
    }

    void Start() { video.Play(); }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        if (t < skipAfter || leaving) return;
        var kb = Keyboard.current; var m = Mouse.current;
        bool skip = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                    || (m != null && m.leftButton.wasPressedThisFrame);
        if (skip) Leave();
        // a clip that fails to load must never trap the player on a black screen
        if (t > 3f && !video.isPlaying && !video.isPrepared) Leave();
    }

    void Leave()
    {
        if (leaving) return;
        leaving = true;
        video.Stop();
        SceneManager.LoadScene(nextScene);
    }

    public bool Leaving => leaving;

    /// <summary>Skip the tape now (the same as pressing Space), for tests or a menu button.</summary>
    public void Skip() => Leave();

    void OnGUI()
    {
        if (t < skipAfter || leaving || string.IsNullOrEmpty(skipHint)) return;
        if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerRight, fontSize = Mathf.RoundToInt(Screen.height * 0.022f), normal = { textColor = new Color(1f, 1f, 1f, 0.55f) } };
        GUI.Label(new Rect(0, 0, Screen.width - Screen.height * 0.04f, Screen.height - Screen.height * 0.035f), skipHint, style);
    }
}
