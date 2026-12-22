using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

/// <summary>
/// The wake-up: the player hangs upside down, holds E to break the strap, falls, and the emergency lamp starts to fail.
/// THE MOTION IS ANIMATION, NOT CODE. Put this script on BobPivot, next to an Animator that has:
///   - a looping default state (the upside-down sway),
///   - a trigger "Free" that goes to a clip rolling the camera 180 to 0 and dropping it,
///   - optional trigger "Jolt" that plays a small shake.
/// In the "Free" clip add two Animation Events: OnLanded (at the moment of the thud) and OnFreed (at the end).
/// The black fade-in at the start comes from ScreenFader.
/// The "Hold [E]" prompt and bar are on the HUD Canvas (HUDPanel). The events below are for the Inspector:
/// add sounds, lights or a Timeline (Release Timeline) without touching code.
/// </summary>
[RequireComponent(typeof(Animator))]
public class OpeningSequence : MonoBehaviour
{
    [Header("Hold E")]
    public float holdSeconds = 4f;
    public float decayPerSecond = 0.5f;
    public float startDelay = 2.5f;                 // wait for the fade-in before showing the prompt

    [Header("Optional sounds and the lamp")]
    public LightFlicker emergencyLamp;              // starts failing on landing
    [Range(0f, 1f)] public float lampAfterLanding = 0.4f;   // how much of its light is left (0 = it dies)
    public AudioSource creakSound;
    public AudioSource snapSound;
    public AudioSource thudSound;

    [Header("Events (Inspector)")]
    public UnityEvent onStruggle;                   // every quarter of the bar (a jolt)
    public UnityEvent onReleased;                   // the strap snaps
    public UnityEvent onLanded;                     // hits the floor
    public UnityEvent onFreedEvent;                 // control returns
    [Tooltip("Optional: a Timeline played when the strap snaps (camera shake, sounds, lamp).")]
    public PlayableDirector releaseTimeline;

    [Header("Testing")]
    public bool skipWithBackspace = true;

    Animator anim;
    PlayerInputs inputs;
    PlayerLook look;
    PlayerMove move;
    Interactor interactor;
    float progress, delay, lastJolt;
    bool freed, finished;
    bool hasJolt;
    GUIStyle style;

    void Awake()
         {
             anim = GetComponent<Animator>();
             look = FindFirstObjectByType<PlayerLook>();
             move = FindFirstObjectByType<PlayerMove>();
             interactor = FindFirstObjectByType<Interactor>();
    
             // Fix: Get PlayerInputs from the player's Interactor component rather than FindFirstObjectByType
            if (interactor != null)
            {
                inputs = interactor.GetComponent<PlayerInputs>();
            }
            if (inputs == null)
            {
                inputs = FindFirstObjectByType<PlayerInputs>();
            }
   
            foreach (var p in anim.parameters) if (p.name == "Jolt") hasJolt = true;
       }

     void Start()
    {
        // the wake-up only plays at the very start of a new game: not after a load, not once anything has happened,
        // and not in the later wings (save files from other playthroughs no longer count, since New Game keeps them)
        var gs = GameState.Instance;
        bool started = SaveSystem.SessionSlot != null
                       || (gs != null && (gs.HasRecKey || gs.HasFuse || gs.PowerRestored || gs.collected.Exists(c => !c.StartsWith("visited_"))))
                       || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Level_Demo";
        if (started)
        {
            if (anim != null) anim.enabled = false;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            Lock(false);
            enabled = false;
            return;
        }
        delay = startDelay;
        Lock(true);
    }

    void Lock(bool locked)
    {
        if (look != null) look.lookEnabled = !locked;
        if (move != null) move.moveEnabled = !locked;
        if (interactor != null) interactor.enabled = !locked;
    }

    void Update()
    {
        if (freed) return;

        if (skipWithBackspace && Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame)
        {
            Release();
            return;
        }

        if (delay > 0f) { delay -= Time.deltaTime; return; }

        if (inputs.InteractHeld) progress += Time.deltaTime / holdSeconds;
        else progress = Mathf.Max(0f, progress - decayPerSecond * Time.deltaTime);

        // a small jolt each quarter of the way
        float quarter = Mathf.Floor(progress * 4f);
        if (quarter > lastJolt)
        {
            lastJolt = quarter;
            if (hasJolt) anim.SetTrigger("Jolt");
            if (creakSound != null) creakSound.Play();
            onStruggle?.Invoke();
        }
        if (progress < 0.25f) lastJolt = 0f;

        if (HUDPanel.Instance != null) HUDPanel.Instance.SetHold(progress);
        if (progress >= 1f) Release();
    }

    void Release()
    {
        freed = true;
        if (HUDPanel.Instance != null) HUDPanel.Instance.SetHold(-1f);
        if (snapSound != null) snapSound.Play();
        anim.SetTrigger("Free");
        if (releaseTimeline != null) releaseTimeline.Play();
        onReleased?.Invoke();
    }

    // ---- called by Animation Events inside the "Free" clip ----

    public void OnLanded()
    {
        if (thudSound != null) thudSound.Play();
        if (emergencyLamp != null)
        {
            if (lampAfterLanding <= 0f) emergencyLamp.Kill();
            else emergencyLamp.Fail(lampAfterLanding);
        }
        onLanded?.Invoke();
    }

    public void OnFreed()
    {
        finished = true;
        Lock(false);
        onFreedEvent?.Invoke();
    }

    void OnGUI()
    {
        if (freed || delay > 0f) return;
        if (HUDPanel.Instance != null && HUDPanel.Instance.holdPrompt != null) return;   // the Canvas shows it

        if (style == null)
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 24 };

        float cx = Screen.width * 0.5f;
        float y = Screen.height * 0.78f;
        GUI.Label(new Rect(cx - 200f, y, 400f, 36f), "Hold [E]", style);

        GUI.color = new Color(1f, 1f, 1f, 0.25f);
        GUI.DrawTexture(new Rect(cx - 120f, y + 40f, 240f, 6f), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 1f, 1f, 0.9f);
        GUI.DrawTexture(new Rect(cx - 120f, y + 40f, 240f * Mathf.Clamp01(progress), 6f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
