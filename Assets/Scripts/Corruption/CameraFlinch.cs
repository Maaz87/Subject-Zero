using System.Collections;
using UnityEngine;

/// <summary>
/// The A2-8 flinch: plays the "Flinch" trigger on the Animator of the player's Main Camera
/// (Assets/Animations/Camera/Camera.controller, clip Camera_Flinch). The movement itself is the clip.
/// If a document is open, it waits until the player closes it, so the flinch is seen.
/// </summary>
public class CameraFlinch : MonoBehaviour
{
    public string trigger = "Flinch";
    public AudioSource sound;          // optional: a sharp breath

    bool waiting;

    public void Play()
    {
        if (!waiting) StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        waiting = true;
        yield return null;
        while (ReaderPanel.Instance != null && ReaderPanel.Instance.IsOpen) yield return null;
        yield return new WaitForSeconds(0.15f);
        var cam = PlayerCamera.Get();
        var anim = cam != null ? cam.GetComponent<Animator>() : null;
        if (anim != null) anim.SetTrigger(trigger);
        if (sound != null) sound.Play();
        waiting = false;
    }
}
