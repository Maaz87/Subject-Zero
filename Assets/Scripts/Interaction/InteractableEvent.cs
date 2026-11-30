using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A ready-made interactable you configure in the Inspector, with no new code.
/// Use it for early tests: the key, a drawer, a light switch.
/// Hook anything to On Interact (for example GameObject.SetActive on the cube to hide it).
/// </summary>
public class InteractableEvent : MonoBehaviour, IInteractable
{
    public string prompt = "Interact";
    public bool oneShot = false;
    public UnityEvent onInteract;

    bool used;

    public string Prompt => (oneShot && used) ? "" : prompt;

    public void Interact(Interactor who)
    {
        if (oneShot && used) return;
        used = true;
        onInteract?.Invoke();
    }
}
