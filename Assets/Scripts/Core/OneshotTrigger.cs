using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// An invisible zone that fires once when the player walks into it (for example the C-3 "Cal?" voice).
/// Add it to an empty object with a collider. The collider is set to Is Trigger automatically,
/// so the player walks straight through it. Hook what should happen in On Enter (play a sound, etc.).
/// </summary>
[RequireComponent(typeof(Collider))]
public class OneShotTrigger : MonoBehaviour
{
    public UnityEvent onEnter;

    [Tooltip("Tick for story moments that must happen only once in the whole game (C-1, C-3), not on every visit to the scene.")]
    public bool oncePerGame;
    [Tooltip("Optional save id for Once Per Game. Empty: scene name + object name.")]
    public string saveId = "";

    bool fired;

    string Id => string.IsNullOrEmpty(saveId) ? gameObject.scene.name + "/" + name : saveId;

    void Start()
    {
        if (oncePerGame && GameState.Instance != null && GameState.Instance.IsCollected(Id)) fired = true;
    }

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (fired) return;
        if (other.GetComponentInParent<PlayerMove>() == null) return;   // only the player counts
        fired = true;
        if (oncePerGame && GameState.Instance != null) GameState.Instance.MarkCollected(Id);
        onEnter?.Invoke();
    }
}