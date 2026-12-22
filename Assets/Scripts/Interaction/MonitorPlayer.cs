using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The control-room monitor and VCR (A3-6). While Locked (or with no power) it shows "No signal".
/// Once unlocked (a FlagGate's On Open calls Unlock), E plays the footage:
/// - the CCTV camera object is switched on (it renders the hidden set into the monitor's Render Texture),
/// - the footage Animator gets the "Play" trigger (all movement is in the Animation clip),
/// - the footage sound and subtitles play through SubtitleDisplay (a TapeData, not added to the journal).
/// On Finished fires when the footage ends (wire StoryFlag.Set for "a3_6").
/// </summary>
public class MonitorPlayer : MonoBehaviour, IInteractable, IPromptOptions
{
    public bool locked = true;
    public bool needsPower = true;
    public TapeData footage;
    public Animator footageAnimator;
    public string playTrigger = "Play";
    public GameObject cctvCamera;
    public UnityEvent onFinished;

    bool playing;

    bool Powered => !needsPower || (GameState.Instance != null && GameState.Instance.PowerRestored);
    bool Ready => !locked && Powered;

    public string Prompt => playing ? "" : (Ready ? "Play the tape" : "No signal");
    public string ActionType => Ready ? "play" : "locked";
    public bool AlwaysShowWord => !Ready;

    public void Unlock() { locked = false; }

    public void Interact(Interactor who)
    {
        if (!Ready || playing) return;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        playing = true;
        if (cctvCamera != null) cctvCamera.SetActive(true);
        if (footageAnimator != null) { footageAnimator.Rebind(); footageAnimator.SetTrigger(playTrigger); }
        if (SubtitleDisplay.Instance != null && footage != null) SubtitleDisplay.Instance.PlayTape(footage);
        float len = footage != null && footage.audioClip != null ? footage.audioClip.length : 20f;
        yield return new WaitForSeconds(len + 0.5f);
        playing = false;
        onFinished?.Invoke();
    }
}
