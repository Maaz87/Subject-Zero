using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// The Warden opens closed doors on his way, even ones the player shut behind them, and leaves them open.
/// A cabinet door or drawer left open in his path he shoves shut instead of walking through it.
/// He only opens full-size doors, never locked or jammed ones.
/// The swing itself is the door's own Animator (Door.Open); this script only decides when. Put it on the Warden.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class WardenDoors : MonoBehaviour
{
    [Tooltip("How far ahead along his path a door is opened (metres).")]
    public float reach = 1.6f;
    [Tooltip("A door counts if its collider is at least this tall (drawers and cabinet doors are smaller).")]
    public float minDoorHeight = 1.7f;
    [Tooltip("An open cabinet door or drawer this close in front of him gets shoved shut.")]
    public float shoveRange = 1.0f;

    NavMeshAgent agent;
    readonly Collider[] found = new Collider[16];

    void Awake() { agent = GetComponent<NavMeshAgent>(); }

    void Update()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh || agent.isStopped) return;
        Vector3 dir = agent.velocity.sqrMagnitude > 0.04f ? agent.velocity.normalized : (agent.steeringTarget - transform.position).normalized;
        if (dir.sqrMagnitude < 0.01f) return;
        dir.y = 0f; dir.Normalize();
        Vector3 c = transform.position + Vector3.up * 1.0f + dir * (reach * 0.5f);
        int n = Physics.OverlapSphereNonAlloc(c, reach * 0.6f, found, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var door = found[i].GetComponentInParent<Door>();
            if (door == null) continue;
            Vector3 to = found[i].bounds.center - transform.position; to.y = 0f;
            if (Vector3.Dot(to.normalized, dir) < 0.2f) continue;       // only things in front of him
            if (found[i].bounds.size.y < minDoorHeight)
            {
                // a cabinet door or drawer left open in his way: he shoves it shut as he passes (no walking through it)
                if (door.IsOpen && to.magnitude < shoveRange) door.Close();
                continue;
            }
            if (door.IsOpen || door.locked) continue;
            door.Open();
        }
    }
}
