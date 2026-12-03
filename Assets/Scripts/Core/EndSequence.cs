using System.Collections;
using UnityEngine;

/// <summary>
/// The end of the demo slice: fade to black, then show the end card.
/// Call Begin() from a OneShotTrigger placed inside the Treatment threshold (On Enter > EndSequence.Begin).
/// </summary>
public class EndSequence : MonoBehaviour
{
    public float fadeSeconds = 3f;
    [TextArea(1, 4)] public string endCard = "END OF THE DEMO SLICE";

    bool running;

    public void Begin()
    {
        if (running) return;
        running = true;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        var fader = ScreenFader.Instance;
        if (fader == null) yield break;
        fader.FadeTo(1f, fadeSeconds);
        yield return new WaitForSeconds(fadeSeconds + 0.3f);
        fader.ShowCard(endCard);
    }
}
