using System.Collections;
using UnityEngine;

/// <summary>
/// The Other's memory flashes (A3-8). Each flash is a first-person clip on the hidden "Memory set":
/// the set's Animator gets the flash's trigger (camera, hands and lights all move in that Animation clip),
/// the Memory camera (drawn over the player's view) is switched on, and the voices play with subtitles.
/// A flash that has been seen is remembered as story flag "flash_N" and never replays.
/// Tommy is never shown: the clips only look at hands, the counter's edge and the floor.
/// </summary>
public class FlashSequence : MonoBehaviour
{
    [System.Serializable] public class Flash { public int number; public string trigger; public TapeData audio; }

    public Flash[] flashes;               // 1 kitchen, 2 porch, 3 the second, 4 the floor
    public Animator memorySet;
    public GameObject memoryCamera;
    public int[] chaseFlashes = { 1, 2, 3 };

    public bool Playing { get; private set; }

    public static bool Seen(int n) => StoryFlag.IsSet("flash_" + n);

    /// <summary>The next chase flash not yet seen, or 0 when all of them have been seen.</summary>
    public int NextChaseFlash()
    {
        foreach (var n in chaseFlashes) if (!Seen(n)) return n;
        return 0;
    }

    public bool ChaseFlashesDone => NextChaseFlash() == 0;

    public Coroutine PlayNumbers(params int[] numbers) => StartCoroutine(Run(numbers, false));
    public Coroutine PlayUnseen(params int[] numbers) => StartCoroutine(Run(numbers, true));

    IEnumerator Run(int[] numbers, bool onlyUnseen)
    {
        Playing = true;
        PlayerFreeze.Set(true);
        var fader = ScreenFader.Instance;
        foreach (var n in numbers)
        {
            if (onlyUnseen && Seen(n)) continue;
            Flash f = null;
            foreach (var x in flashes) if (x.number == n) f = x;
            if (f == null) continue;
            if (fader != null) { fader.FadeTo(1f, 0.25f); yield return new WaitForSeconds(0.3f); }
            memoryCamera.SetActive(true);
            memorySet.Rebind();
            memorySet.SetTrigger(f.trigger);
            if (SubtitleDisplay.Instance != null && f.audio != null) SubtitleDisplay.Instance.PlayTape(f.audio);
            if (fader != null) fader.FadeTo(0f, 0.4f);
            float len = f.audio != null && f.audio.audioClip != null ? f.audio.audioClip.length : 8f;
            yield return new WaitForSeconds(len);
            if (fader != null) { fader.FadeTo(1f, 0.4f); yield return new WaitForSeconds(0.45f); }
            memoryCamera.SetActive(false);
            if (GameState.Instance != null) GameState.Instance.MarkCollected("flash_" + n);
            if (fader != null) fader.FadeTo(0f, 0.6f);
        }
        PlayerFreeze.Set(false);
        Playing = false;
    }
}
