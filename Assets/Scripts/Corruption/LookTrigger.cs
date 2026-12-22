using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Put on a trigger zone. While the player stands in it and looks at Target (within Max Angle),
/// On Look runs (once per entry). Used for C-17: looking into the dark glass in the Procedure Wing.
/// </summary>
[RequireComponent(typeof(Collider))]
public class LookTrigger : MonoBehaviour
{
    public Transform target;
    public float maxAngle = 18f;
    public UnityEvent onLook;

    bool inside, fired;

    void OnTriggerEnter(Collider other) { if (other.GetComponentInParent<PlayerMove>() != null) { inside = true; fired = false; } }
    void OnTriggerExit(Collider other) { if (other.GetComponentInParent<PlayerMove>() != null) inside = false; }

    void Update()
    {
        if (!inside || fired || target == null) return;
        var cam = PlayerCamera.Get(); if (cam == null) return;
        if (Vector3.Angle(cam.transform.forward, target.position - cam.transform.position) <= maxAngle)
        {
            fired = true;
            onLook?.Invoke();
        }
    }
}
