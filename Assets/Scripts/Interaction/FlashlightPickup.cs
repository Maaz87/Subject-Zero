using UnityEngine;

/// <summary>Put on the flashlight prop in the corridor. Needs a collider.</summary>
public class FlashlightPickup : MonoBehaviour, IInteractable
{
    public FlashlightController flashlight;   // optional: found automatically if left empty

    public string Prompt => "Take flashlight";

    public void Interact(Interactor who)
    {
        if (flashlight == null) flashlight = FindFirstObjectByType<FlashlightController>();
        flashlight.Acquire();
        gameObject.SetActive(false);
    }
}
