using UnityEngine;

/// <summary>Put on each battery prop. Needs a collider. Stays in the world if the player is full.</summary>
public class BatteryPickup : MonoBehaviour, IInteractable
{
    public FlashlightController flashlight;   // optional: found automatically if left empty
    [Tooltip("Unique id so this pickup stays gone after Continue. Empty = made from the scene and position.")]
    public string saveId;

    string Id => string.IsNullOrEmpty(saveId)
        ? gameObject.scene.name + "/" + name + "@" + Vector3Int.RoundToInt(transform.position * 10f)
        : saveId;

    void Start()
    {
        // Already taken in the loaded save: stay gone.
        if (GameState.Instance != null && GameState.Instance.IsCollected(Id)) gameObject.SetActive(false);
    }

    public string Prompt => "Take battery";

    public void Interact(Interactor who)
    {
        if (flashlight == null) flashlight = FindFirstObjectByType<FlashlightController>();
        if (flashlight.TryAddBattery())
        {
            if (GameState.Instance != null) GameState.Instance.MarkCollected(Id);
            gameObject.SetActive(false);
        }
    }
}
