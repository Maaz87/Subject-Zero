using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A tin or bottle the player can pick up (E: it goes in the pocket) and throw (left mouse: it flies from the eyes). Where it lands it makes a noise
/// (NoiseSystem, 0.9, not the player's own), so a listening enemy goes to check that spot.
/// Needs a Rigidbody and a Collider. On Landed can play the clatter sound.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ThrowableDecoy : MonoBehaviour, IInteractable, IPromptOptions
{
    public float throwForce = 9f;
    public float loudness = 0.9f;
    public AudioSource clatter;
    public UnityEvent onLanded;

    public static ThrowableDecoy Held { get; private set; }

    Rigidbody body;
    PlayerInputs inputs;
    Transform holdPoint;
    bool flying;

    public string Prompt => Held == null ? "Pick up" : "";
    public string ActionType => "take";
    public bool AlwaysShowWord => false;

    void Awake() { body = GetComponent<Rigidbody>(); }

    public void Interact(Interactor who)
    {
        if (Held != null) return;
        var cam = who.GetComponentInChildren<Camera>();
        if (cam == null) cam = PlayerCamera.Get();
        if (cam == null) return;
        Held = this;
        inputs = who.GetComponentInParent<PlayerInputs>();
        holdPoint = cam.transform;
        flying = false;
        body.isKinematic = true;
        Show(false);
        if (SubtitleDisplay.Instance != null) SubtitleDisplay.Instance.ShowLine("", "Tin can. Left click to throw.", 3f);
    }

    void Show(bool on)
    {
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = on;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = on;
    }

    void Update()
    {
        if (Held != this || inputs == null || holdPoint == null) return;
        if (PlayerState.UIOpen || PlayerState.IsHidden) return;
        if (!inputs.ThrowPressed) return;
        if (!HeldItem.CanThrow) return;        // the tin must be the item in hand
        Held = null;
        transform.position = holdPoint.position + holdPoint.forward * 0.6f;
        Show(true);
        body.isKinematic = false;
        body.linearVelocity = holdPoint.forward * throwForce + Vector3.up * 1.5f;
        body.angularVelocity = Random.insideUnitSphere * 8f;
        flying = true;
    }

    void OnDisable() { if (Held == this) Held = null; }

    void OnCollisionEnter(Collision c)
    {
        if (!flying) return;
        if (c.collider.GetComponentInParent<PlayerMove>() != null) return;
        flying = false;
        if (clatter != null) clatter.Play();
        onLanded?.Invoke();
        NoiseSystem.Emit(transform.position, loudness, false);
    }
}
