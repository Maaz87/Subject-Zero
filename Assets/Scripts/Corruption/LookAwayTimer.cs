using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Watches an object (its renderers). Once the player has seen it, and then looks away from it
/// for Seconds Away in a row, On Looked Away runs once (hide the kitchen table, sharpen the photo).
/// "Seen" means on screen and not hidden behind a wall. Wire On Looked Away in the Inspector.
/// </summary>
public class LookAwayTimer : MonoBehaviour
{
    public GameObject target;
    public float secondsAway = 3f;
    public bool needsToBeSeenFirst = true;
    public UnityEvent onLookedAway;

    bool seen, done;
    float away;
    Renderer[] rends;

    void OnEnable()
    {
        seen = !needsToBeSeenFirst; done = false; away = 0f;
        rends = (target != null ? target : gameObject).GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        if (done) return;
        var cam = PlayerCamera.Get();
        if (cam == null || rends == null || rends.Length == 0) return;
        if (Visible(cam)) { seen = true; away = 0f; return; }
        if (!seen) return;
        away += Time.deltaTime;
        if (away >= secondsAway) { done = true; onLookedAway?.Invoke(); }
    }

    bool Visible(Camera cam)
    {
        var planes = GeometryUtility.CalculateFrustumPlanes(cam);
        foreach (var r in rends)
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            var b = r.bounds;
            if (!GeometryUtility.TestPlanesAABB(planes, b)) continue;
            Vector3 from = cam.transform.position, to = b.center;
            Vector3 d = to - from;
            float dist = d.magnitude;
            // blocked if something else stands in between (walls, shelves); the target itself does not count
            bool blocked = false;
            foreach (var h in Physics.RaycastAll(from, d / dist, dist - 0.05f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(target != null ? target.transform : transform)) continue;
                if (h.collider.GetComponentInParent<PlayerMove>() != null) continue;
                blocked = true; break;
            }
            if (!blocked) return true;
        }
        return false;
    }
}
