using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The final confrontation (A3-9): five beats of The Other's speech, each started by the player's approach
/// or by a timer (Narrative Bible Stage 6). The player can walk and look freely the whole time.
/// Beat 1 when Begin() is called (the last chase flash ends). Beat 2 near the table or 8 s later.
/// Beat 3 within 3 m of the dials. Beat 4a 5 s later; 4b when he looks at the console or The Other (or 6 s);
/// 4c 4 s later. Beat 5 when he reaches for the dials (1.8 m) or 10 s later. Then On Finished (unlock the dials).
/// Each beat is a TapeData (voice + subtitles). The dial hum is silenced for Beat 3's pause.
/// </summary>
public class ConfrontationDirector : MonoBehaviour
{
    public TapeData beat1, beat2, beat3, beat4a, beat4b, beat4c, beat5;
    public Transform table, dials, other;
    public AudioSource dialHum;
    public float beat3SilenceAt = 9.0f, beat3SilenceFor = 3.0f;
    public UnityEvent onBegin;
    public UnityEvent onFinished;

    Transform player, cam;
    bool running;

    public void Begin()
    {
        if (running) return;
        running = true;
        var pm = FindFirstObjectByType<PlayerMove>(); if (pm != null) player = pm.transform;
        var c = PlayerCamera.Get(); if (c != null) cam = c.transform;
        onBegin?.Invoke();
        StartCoroutine(Run());
    }

    float Dist(Transform t) => player == null || t == null ? 999f : Vector3.Distance(Flat(player.position), Flat(t.position));
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

    bool LookingAt(Transform t)
    {
        if (cam == null || t == null) return false;
        return Vector3.Dot(cam.forward, (t.position + Vector3.up - cam.position).normalized) > 0.9f;
    }

    IEnumerator Say(TapeData t)
    {
        if (t == null) yield break;
        if (SubtitleDisplay.Instance != null) SubtitleDisplay.Instance.PlayTape(t);
        yield return new WaitForSeconds(t.audioClip != null ? t.audioClip.length : 5f);
    }

    IEnumerator WaitFor(System.Func<bool> cond, float timeout)
    {
        float t = 0f;
        while (t < timeout && !cond()) { t += Time.deltaTime; yield return null; }
    }

    IEnumerator Run()
    {
        yield return new WaitForSeconds(1.0f);
        yield return Say(beat1);
        yield return WaitFor(() => Dist(table) < 3f, 8f);
        yield return Say(beat2);
        yield return WaitFor(() => Dist(dials) < 3f, 9999f);
        StartCoroutine(HumGap());
        yield return Say(beat3);
        yield return new WaitForSeconds(5f);
        yield return Say(beat4a);
        yield return WaitFor(() => LookingAt(dials) || LookingAt(other), 6f);
        yield return Say(beat4b);
        yield return new WaitForSeconds(4f);
        yield return Say(beat4c);
        yield return WaitFor(() => Dist(dials) < 1.8f, 10f);
        if (dialHum != null) dialHum.volume = 0.35f;     // a single dial hum
        yield return Say(beat5);
        onFinished?.Invoke();
    }

    IEnumerator HumGap()
    {
        if (dialHum == null) yield break;
        float v = dialHum.volume;
        yield return new WaitForSeconds(beat3SilenceAt);
        dialHum.volume = 0f;
        yield return new WaitForSeconds(beat3SilenceFor);
        dialHum.volume = v;
    }
}
