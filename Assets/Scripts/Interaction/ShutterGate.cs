using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A roller shutter the player raises with E and walks under into the next wing, with no fade.
/// THE MOTION IS ANIMATION: the Animator next to this has states Closed (default), Raising (trigger "Raise")
/// and Raised. The Raising clip lifts the panel, switches off the blocking collider and switches on the
/// crossing trigger (a child with ShutterCrossing). This script only keeps the state, plays the sound and
/// starts the background load of the next wing.
/// Unlock() is called by the story (StoryFlag ward_open). Once the next wing has been visited, the shutter is
/// already up when the scene starts again.
/// The crossing maps the player's spot and facing from this shutter to the matching shutter in the next wing:
/// "through" points from this side into the next wing; the arrival anchor is the matching opening there.
/// </summary>
[RequireComponent(typeof(Animator))]
public class ShutterGate : MonoBehaviour, IInteractable, IPromptOptions
{
    [Header("Story")]
    public bool locked = true;
    public string lockedPrompt = "Chained shut";
    public string openPrompt = "Raise the shutter";

    [Header("Next wing")]
    public string sceneName = "Ward";
    [Tooltip("World point on the floor in the middle of this opening.")]
    public Vector3 anchor = new Vector3(0f, 0f, -34.95f);
    [Tooltip("Direction (yaw, degrees) pointing from this side through the opening.")]
    public float throughYaw = 180f;
    [Tooltip("Matching point in the next wing (middle of its opening, on the floor).")]
    public Vector3 arrivalAnchor = new Vector3(0f, 0f, 0.25f);
    [Tooltip("Direction (yaw, degrees) pointing away from the opening into the next wing.")]
    public float arrivalYaw = 0f;
    public string arrivalTag = "hub_shutter";

    [Header("Optional")]
    public AudioSource raiseSound;
    public UnityEvent onRaised;

    Animator anim;
    bool raised, crossed;

    public string Prompt => raised ? "" : (locked ? lockedPrompt : openPrompt);
    public string ActionType => locked ? "locked" : "use";
    public bool AlwaysShowWord => locked;

    void Awake() { anim = GetComponent<Animator>(); }

    public void Unlock()
    {
        locked = false;
        // coming back after Ward C was reached: the shutter is already up
        if (!raised && GameState.Instance != null && GameState.Instance.IsCollected(WorldState.Visited(sceneName)))
        {
            raised = true;
            anim.Play("Raised", 0, 1f);
        }
    }

    public void Interact(Interactor who)
    {
        if (locked || raised) return;
        raised = true;
        anim.SetTrigger("Raise");
        if (raiseSound != null) raiseSound.Play();
        if (SceneLoader.Instance != null) SceneLoader.Instance.Preload(sceneName);
        onRaised?.Invoke();
    }

    /// <summary>Called by the crossing trigger behind the opening.</summary>
    public void Cross(Transform player)
    {
        if (crossed || locked || SceneLoader.Instance == null) return;
        crossed = true;
        Quaternion from = Quaternion.Euler(0f, throughYaw, 0f), to = Quaternion.Euler(0f, arrivalYaw, 0f);
        Vector3 local = Quaternion.Inverse(from) * (player.position - anchor);
        Vector3 pos = arrivalAnchor + to * local;
        float yaw = player.eulerAngles.y - throughYaw + arrivalYaw;
        var look = player.GetComponentInChildren<PlayerLook>() ?? FindFirstObjectByType<PlayerLook>();
        SceneLoader.Instance.LoadSeamless(sceneName, pos, yaw, look != null ? look.Pitch : 0f, arrivalTag);
    }
}
