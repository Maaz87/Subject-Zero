using System.Collections;
using UnityEngine;

/// <summary>
/// A short involuntary flinch of the player's view (A2-8: the face in the photograph).
/// Call Play() from an Inspector event. If a document is open, the flinch waits until it is closed,
/// so the player sees it. It never takes control away for more than a fraction of a second.
/// </summary>
public class CameraFlinch : MonoBehaviour
{
    public float pitchKick = -5f;      // degrees, negative looks up and away
    public float yawKick = 3f;
    public float backKick = 0.05f;     // metres
    public float kickTime = 0.08f;
    public float settleTime = 0.6f;
    public AudioSource sound;          // optional: a sharp breath

    bool playing;

    public void Play()
    {
        if (!playing) StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        playing = true;
        yield return null;
        while (ReaderPanel.Instance != null && ReaderPanel.Instance.IsOpen) yield return null;
        yield return new WaitForSeconds(0.15f);
        var cam = Camera.main != null ? Camera.main.transform : null;
        if (cam == null) { playing = false; yield break; }
        Quaternion baseRot = cam.localRotation;
        Vector3 basePos = cam.localPosition;
        if (sound != null) sound.Play();
        float t = 0f, total = kickTime + settleTime;
        while (t < total)
        {
            t += Time.deltaTime;
            float k = t < kickTime ? t / kickTime : 1f - Mathf.SmoothStep(0f, 1f, (t - kickTime) / settleTime);
            cam.localRotation = baseRot * Quaternion.Euler(pitchKick * k, yawKick * k, 0f);
            cam.localPosition = basePos - Vector3.forward * backKick * k;
            yield return null;
        }
        cam.localRotation = baseRot;
        cam.localPosition = basePos;
        playing = false;
    }
}
