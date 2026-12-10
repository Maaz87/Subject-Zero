using System.Collections;
using UnityEngine;

/// <summary>
/// C-12 "The Second": all sound drops out for exactly one second, then comes back with a heartbeat
/// and the kitchen buzz. It happens twice in a whole game, each once: when corruption first reaches
/// 60 (c12_cross) and at the A3-1 tape's "second" line (c12_tape, called by a SecondCue in Treatment).
/// Lives on GameSystems. Audio only; it never takes control from the player.
/// </summary>
public class TheSecond : MonoBehaviour
{
    public static TheSecond Instance { get; private set; }

    public AudioSource source;            // 2D
    public AudioClip heartbeatAndBuzz;
    public float crossAt = 60f;
    public float crossDelay = 1.5f;

    bool busy;
    float crossedTime = -1f;

    void Awake() { Instance = this; }

    void Update()
    {
        var cm = CorruptionManager.Instance; var gs = GameState.Instance;
        if (busy || cm == null || gs == null || gs.IsCollected("c12_cross")) return;
        if (cm.value < crossAt) { crossedTime = -1f; return; }
        if (crossedTime < 0f) crossedTime = Time.time;
        if (Time.time - crossedTime >= crossDelay && cm.CanFireEvent()) Fire("c12_cross");
    }

    /// <summary>Plays the one-second silence once per id (c12_cross or c12_tape).</summary>
    public void Fire(string id)
    {
        var gs = GameState.Instance;
        if (busy || (gs != null && gs.IsCollected(id))) return;
        if (gs != null) gs.MarkCollected(id);
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        busy = true;
        float was = AudioListener.volume;
        AudioListener.volume = 0f;
        yield return new WaitForSecondsRealtime(1.0f);
        AudioListener.volume = was;
        if (source != null && heartbeatAndBuzz != null) source.PlayOneShot(heartbeatAndBuzz);
        busy = false;
    }
}
