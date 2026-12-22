using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A deliberate "hold E for 2 seconds" action (the three final choices at the dials).
/// While Locked it shows nothing. Look at it and keep E held: the prompt fills up; let go and it resets.
/// When the hold completes, On Complete fires once (wire EndingController in the Inspector).
/// </summary>
public class HoldAction : MonoBehaviour, IInteractable, IPromptOptions
{
    public string label = "Turn the dials back";
    public float holdSeconds = 2f;
    public bool locked = true;
    public UnityEvent onComplete;

    float held;
    bool done;
    Interactor interactor;
    PlayerInputs inputs;

    public string Prompt
    {
        get
        {
            if (locked || done) return "";
            if (held <= 0f) return "Hold  " + label;
            int filled = Mathf.Clamp(Mathf.RoundToInt(held / holdSeconds * 10f), 0, 10);
            return label + "  " + new string('|', filled) + new string('.', 10 - filled);
        }
    }
    public string ActionType => "hold";
    public bool AlwaysShowWord => true;

    public void Unlock() { locked = false; }
    public bool IsAvailable => !locked && !done;
    /// <summary>Choose this action straight away (the ending choice popup).</summary>
    public void Complete() { if (locked || done) return; done = true; onComplete?.Invoke(); }
    public void Lock() { locked = true; held = 0f; }

    public void Interact(Interactor who)
    {
        if (locked || done) return;
        interactor = who;
        inputs = who.GetComponent<PlayerInputs>();
    }

    void Update()
    {
        if (locked || done || interactor == null || inputs == null) return;
        bool looking = ReferenceEquals(interactor.Current, this);
        if (looking && inputs.InteractHeld)
        {
            held += Time.deltaTime;
            if (held >= holdSeconds) { done = true; onComplete?.Invoke(); }
        }
        else held = 0f;
    }
}
