using UnityEngine;

/// <summary>
/// A door opened and closed with E. Put this on the HINGE object (its pivot at the hinge edge) and make the
/// door slab, with its collider, a child of it. Closed doors block the player; the collider moves with the slab.
/// Motion: assign an Animator with a bool parameter "Open" to play your own open/close clips,
/// or leave it empty and the hinge simply rotates by openAngle.
/// Locked doors show "Locked" (always with the word) and rattle. Call Unlock() when the player has the key.
/// A one-way door (the fire door) only works from its front side (the side its forward arrow points to).
/// </summary>
public class Door : MonoBehaviour, IInteractable, IPromptOptions
{
    [Header("Motion")]
    public Animator animator;               // optional, needs a bool parameter named "Open"
    public float openAngle = 90f;           // used when there is no Animator
    public float turnSpeed = 150f;          // degrees per second

    [Header("State")]
    public bool locked;
    [Tooltip("What the player sees on a locked door: say what opens it (\"Locked: needs the REC. key\").")]
    public string lockedPrompt = "Locked";
    public bool startOpen;
    public bool oneWay;
    public Transform frontSide;             // optional; this object's own forward is used if empty

    [Header("Sound (optional)")]
    public AudioSource audioSource;
    public AudioClip openClip, closeClip, lockedClip;

    bool isOpen;
    Quaternion closedRot, openRot;
    Transform viewer;

    public bool IsOpen => isOpen;

    /// <summary>Fires when the PLAYER opens or closes any door (the Echo's ActionRecorder listens).</summary>
    public static event System.Action<Door, bool> PlayerToggled;

    void Awake()
    {
        closedRot = transform.localRotation;
        openRot = closedRot * Quaternion.Euler(0f, openAngle, 0f);
        isOpen = startOpen;
        if (animator != null) animator.SetBool("Open", isOpen);
        else if (isOpen) transform.localRotation = openRot;
    }

    void Start()
    {
        var interactor = FindFirstObjectByType<Interactor>();
        if (interactor != null) viewer = interactor.transform;
    }

    void Update()
    {
        if (animator != null) return;
        Quaternion target = isOpen ? openRot : closedRot;
        transform.localRotation = Quaternion.RotateTowards(transform.localRotation, target, turnSpeed * Time.deltaTime);
    }

    bool OnWrongSide()
    {
        if (!oneWay || viewer == null) return false;
        Transform f = frontSide != null ? frontSide : transform;
        return Vector3.Dot(viewer.position - f.position, f.forward) < 0f;
    }

    // ---- IInteractable ----
    public string Prompt
    {
        get
        {
            if (OnWrongSide()) return "";            // the blank fire door on the Hub side shows nothing
            if (locked) return string.IsNullOrEmpty(lockedPrompt) ? "Locked" : lockedPrompt;
            return isOpen ? "Close" : "Open";
        }
    }

    public void Interact(Interactor who)
    {

        if (OnWrongSide()) return;
        if (locked) { Play(lockedClip); return; }

        isOpen = !isOpen;
        if (animator != null) animator.SetBool("Open", isOpen);
        Play(isOpen ? openClip : closeClip);
        PlayerToggled?.Invoke(this, isOpen);
    }

    // ---- IPromptOptions ----
    public string ActionType => locked ? "locked" : "door";
    public bool AlwaysShowWord => locked;

    // ---- called by other scripts ----
    public void Unlock() { locked = false; }
    public void Lock() { locked = true; }

    /// <summary>Opens the door from a script or an Inspector event (ignores the lock).</summary>
    public void Open() { SetOpen(true); }
    /// <summary>Closes the door from a script or an Inspector event.</summary>
    public void Close() { SetOpen(false); }

    public void SetOpen(bool open)
    {
        if (isOpen == open) return;
        isOpen = open;
        if (animator != null) animator.SetBool("Open", isOpen);
        Play(isOpen ? openClip : closeClip);
    }

    void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }
}
