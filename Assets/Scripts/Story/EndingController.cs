using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The three endings (Narrative Bible Stage 10). Each HoldAction's On Complete calls one method here.
/// The ending depends only on that action: never on corruption, documents found or difficulty.
/// All movement and light changes are Animation clips on the Ending rig (triggers Ending1, Ending2, Ending3Open,
/// Ending3Lights) and on The Other (triggers Merge, Thin). This script only orders them and shows the cards.
/// </summary>
public class EndingController : MonoBehaviour
{
    public HoldAction[] choices;
    public OtherAI other;
    public FlashSequence flashes;
    public Animator rig;
    public AudioSource dialHum, kitchenBuzz, sparks;
    public TapeData end1a, end1b, end2a, end2b, end3;
    public Transform lampSpot;             // ending 3: where The Other stands, back turned
    public GameObject exitTrigger;         // ending 3: the walk-out trigger (off until then)
    public GameObject exitBlocker;         // ending 3: the closed exit door's collider

    [TextArea] public string card1 = "It was heavy. It was his.";
    [TextArea] public string card2 = "No one called him Cal again.";
    [TextArea] public string card3 = "He told them everything about the building. He told them nothing about the kitchen.";
    public string title = "SUBJECT ZERO";
    public string menuScene = "MainMenu";

    bool started;

    bool Begin()
    {
        if (started) return false;
        started = true;
        foreach (var c in choices) if (c != null) c.Lock();
        return true;
    }

    public void TakeItBack() { if (Begin()) { Trophies.EndingReached(1); StartCoroutine(Ending1()); } }
    public void BreakIt() { if (Begin()) { Trophies.EndingReached(2); StartCoroutine(Ending2()); } }
    public void LeaveWithTheTruth() { if (Begin()) { Trophies.EndingReached(3); StartCoroutine(Ending3()); } }

    IEnumerator Say(TapeData t)
    {
        if (t == null) yield break;
        if (SubtitleDisplay.Instance != null) SubtitleDisplay.Instance.PlayTape(t);
        yield return new WaitForSeconds(t.audioClip != null ? t.audioClip.length : 3f);
    }

    IEnumerator Ending1()
    {
        if (rig != null) rig.SetTrigger("Ending1");          // the dials turn back
        PlayerFreeze.Set(true);
        other.WalkToPlayer();
        float t = 0f; while (t < 8f && !other.Arrived) { t += Time.deltaTime; yield return null; }
        yield return Say(end1a);                              // "There you are."
        other.PlayTrigger("Merge");                           // it steps into him
        yield return new WaitForSeconds(1.8f);
        if (flashes != null) { flashes.PlayUnseen(2, 3, 4); yield return null; while (flashes.Playing) yield return null; }
        PlayerFreeze.Set(true);
        if (dialHum != null) dialHum.Stop();
        if (kitchenBuzz != null) kitchenBuzz.Stop();
        if (rig != null) rig.SetTrigger("Calm");              // one steady lamp
        yield return new WaitForSeconds(1.5f);
        yield return Say(end1b);                              // "Tommy." ... "I'm here."
        yield return Card(card1);
    }

    IEnumerator Ending2()
    {
        PlayerFreeze.Set(true);
        other.PlayTrigger("Thin");
        yield return Say(end2a);                              // "Don't. He's in here."
        if (sparks != null) sparks.Play();
        if (dialHum != null) dialHum.Stop();
        if (rig != null) rig.SetTrigger("Ending2");           // sparks, lights out one by one, daylight at the exit
        yield return new WaitForSeconds(5f);
        yield return Say(end2b);                              // "It's quiet."
        yield return Card(card2);
    }

    IEnumerator Ending3()
    {
        if (rig != null) rig.SetTrigger("Ending3Open");       // the tapes are taken, the exit door opens
        if (exitBlocker != null) exitBlocker.SetActive(false);
        yield return Say(end3);                               // "Go on. Tell them about the building." ... "I'll be here."
        other.StandAt(lampSpot);
        if (exitTrigger != null) exitTrigger.SetActive(true);
    }

    /// <summary>Ending 3: called by the exit trigger when he reaches the door.</summary>
    public void ExitReached()
    {
        StartCoroutine(Exit());
    }

    IEnumerator Exit()
    {
        if (rig != null) rig.SetTrigger("Ending3Lights");     // the lights die behind him
        yield return new WaitForSeconds(2.5f);
        yield return Card(card3);
    }

    IEnumerator Card(string text)
    {
        PlayerFreeze.Set(true);
        var f = ScreenFader.Instance;
        if (f != null) { f.FadeTo(1f, 2f); yield return new WaitForSeconds(2.3f); f.ShowCard(text); }
        yield return new WaitForSeconds(5f);
        if (f != null) f.ShowCard(title);
        yield return new WaitForSeconds(4f);
        if (f != null) f.ShowCard("");
        PlayerFreeze.Set(false);
        SubjectZeroMainMenu.OpenCreditsNext = true;
        SceneManager.LoadScene(menuScene);
        if (f != null) f.FadeTo(0f, 1.5f);      // the fader lives on GameSystems, so it fades in over the menu
    }
}
