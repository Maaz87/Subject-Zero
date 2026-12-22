using UnityEngine;

/// <summary>Trigger just past a raised ShutterGate: when the player walks in, the next wing takes over with no fade.
/// Needs a collider with Is Trigger ticked; the shutter's Raising clip switches the collider on.</summary>
public class ShutterCrossing : MonoBehaviour
{
    public ShutterGate gate;

    void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponentInParent<PlayerMove>();
        if (player == null || gate == null) return;
        gate.Cross(player.transform);
    }
}
