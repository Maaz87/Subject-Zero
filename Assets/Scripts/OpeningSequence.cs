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

    [Header("Scalpel wake-up (all motion is Animation clips; leave Arms empty for the old hold-E version)")]
    [Tooltip("First-person patient arms: triggers Reach, Grab, Cut, Stroke, Gone.")]
    public Animator armsAnimator;
    [Tooltip("The scalpel in the right hand: trigger Show.")]
    public Animator scalpelInHand;
    [Tooltip("The instrument tray: trigger Take (scalpel off the tray, forceps fall).")]
    public Animator trayAnimator;
    [Tooltip("The ankle strap seen while cutting: int Stage 0..4 (0 hidden, 1 whole, 2 nicked, 3 deep, 4 snapped).")]
    public Animator strapAnimator;
    public int strokesToCut = 6;
    [Tooltip("The chain, ankle strap and legs hanging from the ceiling hook (world space): float Swing, trigger Cut.")]
    public Animator hangRig;
    [Tooltip("Swing build-up per W press in rhythm, and how fast it dies down.")]
    public float swingPerPress = 0.2f, swingDecay = 0.18f;
    public AudioSource takeSound, clatterSound, sawSound, footstepsAbove;

    [Header("Testing")]
    public bool skipWithBackspace = true;

    Animator anim;
    PlayerInputs inputs;
    PlayerLook look;
    PlayerMove move;
    Interactor interactor;
    float progress, delay, lastJolt;
    bool freed, finished;
    enum Wake { Swing, Grab, Cut, Done }
    Wake wake = Wake.Swing;
    float swing, lastSidePress = -10f, cutReady, strokeCooldown;
    int strokes;
    bool wasForward;
    bool reaching;
    bool Scalpel => armsAnimator != null && strapAnimator != null;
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
            MarkFree();
            if (Scalpel) JumpToAfter();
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
        // the scalpel wake-up lets the head turn a little while hanging, so the chain and strap above can be seen
        if (look != null) { look.lookEnabled = !locked || Scalpel; look.Hanging = locked && Scalpel; }
        if (move != null) move.moveEnabled = !locked;
        if (interactor != null) interactor.enabled = !locked;
    }

    void Update()
    {
        if (freed) return;

        if (skipWithBackspace && Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame)
        {
            if (Scalpel) { wake = Wake.Done; JumpToAfter(); }
            Release();
            return;
        }

        if (delay > 0f) { delay -= Time.deltaTime; return; }

        if (Scalpel) { UpdateScalpel(); return; }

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
        if (look != null) { look.Hanging = false; look.lookEnabled = false; }   // eases back to straight ahead for the fall
        if (HUDPanel.Instance != null) HUDPanel.Instance.SetHold(-1f);
        if (snapSound != null) snapSound.Play();
        anim.SetTrigger("Free");
        if (releaseTimeline != null) releaseTimeline.Play();
        onReleased?.Invoke();
    }

    // ---- the scalpel wake-up: swing to the tray, take the scalpel, curl up and cut the strap ----
    // Input goes through these public steps so a test (or a cutscene) can drive the same path.

    void UpdateScalpel()
    {
        switch (wake)
        {
            case Wake.Swing:
                swing = Mathf.Max(0f, swing - swingDecay * Time.deltaTime);
                bool w = inputs.Move.y > 0.5f;              // W only: the tray is straight ahead
                if (w && !wasForward) SwingPress(1);
                wasForward = w;
                // damped, so the swing grows and dies away smoothly instead of stepping with each press
                anim.SetFloat("Swing", swing, 0.35f, Time.deltaTime);
                if (hangRig != null) hangRig.SetFloat("Swing", swing, 0.35f, Time.deltaTime);
                if (swing >= 0.95f && !reaching) { reaching = true; armsAnimator.SetTrigger("Reach"); }
                if (swing >= 0.95f || reaching) { HUD("[E]  Take the scalpel", 1f); if (inputs.InteractPressed) TakeScalpel(); }
                else HUD("[W]  Swing towards the tray", swing);
                break;
            case Wake.Grab:
                SettleSwing();
                cutReady -= Time.deltaTime;
                if (cutReady <= 0f) { wake = Wake.Cut; anim.SetTrigger("Curl"); armsAnimator.SetTrigger("Cut"); strapAnimator.SetInteger("Stage", 1); if (hangRig != null) hangRig.SetTrigger("Curl"); }
                HUD("", -1f);
                break;
            case Wake.Cut:
                SettleSwing();
                strokeCooldown -= Time.deltaTime;
                HUD("[Click]  Cut the strap", strokes / (float)strokesToCut);
                bool click = inputs.ThrowPressed || (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame) || inputs.InteractPressed;
                if (click) Stroke();
                break;
        }
    }

    /// <summary>One W press (side is ignored; kept so tests and cutscenes can call it). Presses in rhythm build the swing,
    /// mashing does little. Silent: the creak is gone.</summary>
    public void SwingPress(int side)
    {
        if (wake != Wake.Swing) return;
        float gap = Time.time - lastSidePress;
        swing = Mathf.Clamp01(swing + (gap > 0.2f && gap < 1.4f ? swingPerPress : swingPerPress * 0.4f));
        lastSidePress = Time.time;
        onStruggle?.Invoke();                         // no camera jolt per press: it made the swing look jerky
    }

    /// <summary>E at the top of the swing: the hand closes on the scalpel and the forceps fall.</summary>
    public void TakeScalpel()
    {
        if (wake != Wake.Swing) return;
        wake = Wake.Grab; cutReady = 1.1f; swing = 0f;
        armsAnimator.SetTrigger("Grab");
        if (scalpelInHand != null) scalpelInHand.SetTrigger("Show");
        if (trayAnimator != null) trayAnimator.SetTrigger("Take");
        // silent on purpose: the scalpel ring and forceps clatter sounded like beeping (takeSound / clatterSound left unplayed)
    }

    /// <summary>One cut at the strap. Halfway through, something walks overhead; the last one snaps it.</summary>
    public void Stroke()
    {
        if (wake != Wake.Cut || strokeCooldown > 0f) return;
        strokeCooldown = 0.32f; strokes++;
        armsAnimator.SetTrigger("Stroke");
        if (sawSound != null) sawSound.Play();
        if (hasJolt) anim.SetTrigger("Jolt");
        int stage = strokes >= strokesToCut ? 4 : 1 + strokes * 3 / strokesToCut;
        strapAnimator.SetInteger("Stage", Mathf.Clamp(stage, 1, 4));
        if (strokes == strokesToCut / 2 && footstepsAbove != null) footstepsAbove.Play();
        if (strokes >= strokesToCut)
        {
            wake = Wake.Done; armsAnimator.SetTrigger("Gone"); HUD("", -1f);
            if (hangRig != null) { hangRig.SetFloat("Swing", 0f); hangRig.SetTrigger("Cut"); }
            Invoke(nameof(HideStrapView), 0.35f);       // the snapped strap leaves the screen; its torn end stays on the chain
            Release();
        }
    }

    /// <summary>After the grab the swing dies away over about a second instead of stopping dead.</summary>
    void SettleSwing()
    {
        anim.SetFloat("Swing", 0f, 0.45f, Time.deltaTime);
        if (hangRig != null) hangRig.SetFloat("Swing", 0f, 0.45f, Time.deltaTime);
    }

    void HideStrapView() { if (strapAnimator != null) strapAnimator.SetInteger("Stage", 0); }

    public bool WakeFinished => finished;
    public float SwingAmount => swing;

    /// <summary>The wake-up already happened (a loaded game, or skipped): arms gone, strap gone, scalpel off the tray.</summary>
    void JumpToAfter()
    {
        if (armsAnimator != null) armsAnimator.Play("Gone", 0, 1f);
        if (strapAnimator != null) strapAnimator.SetInteger("Stage", 0);
        if (trayAnimator != null) trayAnimator.Play("Taken", 0, 1f);
        if (hangRig != null) hangRig.Play("Cut", 0, 1f);
        HUD("", -1f);
    }

    /// <summary>The first objective ("Free yourself") is done once the player stands on the floor.</summary>
    static void MarkFree()
    {
        var gs = GameState.Instance;
        if (gs != null && !gs.collected.Contains("woke_free")) gs.collected.Add("woke_free");
    }

    void HUD(string label, float p) { if (HUDPanel.Instance != null) HUDPanel.Instance.SetWake(label, p); }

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
        MarkFree();
        Lock(false);
        onFreedEvent?.Invoke();
    }

    void OnGUI()
    {
        if (freed || delay > 0f || Scalpel) return;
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
