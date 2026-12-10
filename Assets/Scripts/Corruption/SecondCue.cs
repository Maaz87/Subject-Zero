using System.Collections;
using UnityEngine;

/// <summary>
/// Starts C-12 "The Second" a set time after Play() (wire it to the A3-1 tape's On First Played,
/// with Delay = the moment Callum says "There was a second.").
/// </summary>
public class SecondCue : MonoBehaviour
{
    public string eventId = "c12_tape";
    public float delay = 31f;

    public void Play() { StartCoroutine(Wait()); }

    IEnumerator Wait()
    {
        yield return new WaitForSeconds(delay);
        if (TheSecond.Instance != null) TheSecond.Instance.Fire(eventId);
    }
}
