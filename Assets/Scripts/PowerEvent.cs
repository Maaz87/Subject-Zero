using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// What happens when the fuse goes in: the hall lights come back one after another (from the alcove outward),
/// the Treatment door unlocks, and anything else you hook into On Restored (the Hub changes, the Warden).
/// Put it on an empty object called PowerEvent and fill in the fields.
/// </summary>
public class PowerEvent : MonoBehaviour
{
    [Header("Fill these in")]
    public GameObject hallLights;            // the HallLights parent (unticked in the scene until now)
    public Door treatmentDoor;               // the Treatment door's hinge object
    public AudioSource clunk;                // optional: the heavy fuse sound
    public float secondsBetweenLights = 0.4f;

    [Header("Anything else (Hub changes, switch on the Warden...)")]
    public UnityEvent onRestored;

    bool started;

    /// <summary>
    /// For loading a checkpoint saved after the fuse: lights on at once, no sound, no sequence.
    /// Hook it to ApplyOnLoad > When Power Restored. (The Warden and his voice have their own rows there.)
    /// </summary>
    public void RestoreInstant()
    {
        started = true;
        if (treatmentDoor != null) treatmentDoor.Unlock();
        if (hallLights != null)
        {
            hallLights.SetActive(true);
            foreach (var l in hallLights.GetComponentsInChildren<Light>(true)) l.enabled = true;
        }
    }

    public void Restore()
    {
        if (started) return;
        started = true;
        if (GameState.Instance != null) GameState.Instance.MarkPowerRestored();
        if (clunk != null) clunk.Play();
        StartCoroutine(Sequence());
    }

    IEnumerator Sequence()
    {
        if (treatmentDoor != null) treatmentDoor.Unlock();

        if (hallLights != null)
        {
            hallLights.SetActive(true);
            // nearest the alcove first: the alcove is at the most negative z
            var lights = hallLights.GetComponentsInChildren<Light>(true).OrderBy(l => l.transform.position.z).ToArray();
            foreach (var l in lights) l.enabled = false;
            foreach (var l in lights)
            {
                l.enabled = true;
                yield return new WaitForSeconds(secondsBetweenLights);
            }
        }

        onRestored?.Invoke();
    }
}
