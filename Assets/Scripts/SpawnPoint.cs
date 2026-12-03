using UnityEngine;

/// <summary>
/// Where the player appears when arriving in a scene through a SceneExit with this id.
/// Put it on an empty object at floor level; the arrow shows which way the player will face (blue Z axis).
/// </summary>
public class SpawnPoint : MonoBehaviour
{
    public string id = "start";

    public static SpawnPoint Find(string wantedId)
    {
        foreach (var sp in FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None))
            if (sp.id == wantedId) return sp;
        return null;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, 0.35f);
        Gizmos.DrawRay(transform.position + Vector3.up * 0.9f, transform.forward * 0.8f);
    }
}
