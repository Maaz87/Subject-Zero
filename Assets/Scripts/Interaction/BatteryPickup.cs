using UnityEngine;

/// <summary>Put on each battery prop. Needs a collider. Stays in the world if the player is full.</summary>
public class BatteryPickup : MonoBehaviour, IInteractable
{
    public FlashlightController flashlight;   // optional: found automatically if left empty

    public string Prompt => "Take battery";

    public void Interact(Interactor who)
    {
        if (flashlight == null) flashlight = FindFirstObjectByType<FlashlightController>();
        if (flashlight.TryAddBattery())
            gameObject.SetActive(false);
    }
}
