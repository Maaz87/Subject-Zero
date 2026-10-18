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

    bool fired;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (fired) return;
        if (other.GetComponentInParent<PlayerMovement>() == null) return;   // only the player counts
        fired = true;
        onEnter?.Invoke();
    }
}