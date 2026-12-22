using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The Treatment-door beat at the end of the Records act: fade to black, then either show an end card
/// (the old demo ending) or, if End Card is empty, run On Finished and fade back in so the game goes on
/// (in the full game On Finished opens the Ward shutter in the Hub).
/// Call Begin() from a OneShotTrigger placed inside the Treatment threshold (On Enter > EndSequence.Begin).
/// </summary>
public class EndSequence : MonoBehaviour
{
    public float fadeSeconds = 3f;
    [TextArea(1, 4)] public string endCard = "";
    [Tooltip("Seconds the screen stays black before fading back in (only when End Card is empty).")]
    public float holdBlackSeconds = 1.5f;
    public UnityEvent onFinished;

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

        if (!string.IsNullOrEmpty(endCard))
        {
            fader.ShowCard(endCard);
            yield break;
        }

        onFinished?.Invoke();
        yield return new WaitForSeconds(holdBlackSeconds);
        fader.FadeTo(0f, fadeSeconds * 0.5f);
    }
}
