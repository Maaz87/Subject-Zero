using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The Echo (Subject 1). She copies whoever she sees.
/// - First glimpse (every difficulty): call FirstGlimpse() from a trigger. Her one line plays; on Hard
///   she is seen in her cell doorway for a moment, then the cell door shuts.
/// - Begin() (call it when the keyring is taken):
///     Hard: she walks the exact path the player walked a couple of seconds later, and opens and closes
///           the same doors. The gap shrinks. Turning back into her gets you caught.
///           Standing still once the gap is gone makes her stop too, and sit. That ends her for good.
///     Easy and Normal: only traces. Nobody is seen, but the doors you used open and close behind you.
/// Lines are triggered by what she is doing, never by a timer alone. Clips and subtitle text are set
/// in the Inspector (the voices are TTS placeholders until real recordings exist).
/// Needs an ActionRecorder in the scene.
/// </summary>
public class EchoAI : MonoBehaviour
{
    [System.Serializable]
    public class Line
    {
        public string id;
        public AudioClip clip;
        [TextArea] public string text;
        [Tooltip("Her own voice (E-10, E-11): dry and close, played flat instead of from her position.")]
        public bool closeMic;
    }

    public enum Mode { Waiting, Trace, Copy, Sitting, Done }

    [Header("Parts")]
    [Tooltip("The visible figure (a child object). Only shown on Hard.")]
    public GameObject figure;
    [Tooltip("Animator on the figure: bool Walking, trigger Sit.")]
    public Animator animator;
    [Tooltip("3D AudioSource for her voice.")]
    public AudioSource voice;
    [Tooltip("Where she is glimpsed (her cell doorway).")]
    public Transform glimpsePoint;
    [Tooltip("Her cell door: it shuts after the glimpse.")]
    public Door glimpseDoor;

    [Header("Copying (Hard)")]
    public float startLag = 2.2f;
    public float minLag = 0.8f;
    public float lagShrinkPerSecond = 0.05f;
    [Tooltip("While you stand still she stops this far behind you.")]
    public float keepBack = 1.4f;
    [Tooltip("Walking back into her this close catches you.")]
    public float catchRange = 1.0f;
    [Tooltip("Seconds of standing still (once the gap is gone) that make her sit.")]
    public float stillToSit = 4f;
    public float sitRange = 3f;

    [Header("Traces (Easy, Normal)")]
    public float traceLag = 3f;
    public float traceSeconds = 90f;

    [Header("Lines")]
    public Line firstGlimpse;          // E-1
    public Line copiesPause;           // E-2
    public Line copiesDoorClose;       // E-3
    public Line dayRoomIdle;           // E-4 (only while she is in the day room)
    public Line idleLine;              // E-5
    [Tooltip("The day room area, for E-4.")]
    public Bounds dayRoom = new Bounds(new Vector3(-7f, 1.5f, 16f), new Vector3(10f, 3f, 8f));
    public Line[] anticipating;        // E-6, E-7, E-8
    public Line quiet;                 // E-10
    public Line lastLine;              // E-11

    [Header("Story")]
    [Tooltip("GameState flag set when she sits (or the player leaves the Ward). She never starts again after that.")]
    public string doneFlag = "echo_done";
    public UnityEvent onCopyStart;
    public UnityEvent onSat;
    public UnityEvent onCaught;

    public Mode CurrentMode => mode;

    Mode mode = Mode.Waiting;
    ActionRecorder recorder;
    Interactor interactor;
    float lag, cursor, copyStart, traceTimer, idleTimer, anticipateTimer;
    int anticipateIndex;
    bool glimpsed, saidPause, saidDoor, appeared;

    void Start()
    {
        recorder = ActionRecorder.Instance;
        interactor = FindFirstObjectByType<Interactor>();
        if (figure != null) figure.SetActive(false);
        if (StoryFlag.IsSet(doneFlag)) mode = Mode.Done;
    }

    bool IsHard => Difficulty.Current == DifficultyLevel.Hard;

    // ---------------------------------------------------------------- called from Inspector events

    public void FirstGlimpse()
    {
        if (glimpsed || mode == Mode.Done) return;
        glimpsed = true;
        StartCoroutine(Glimpse());
    }

    IEnumerator Glimpse()
    {
        if (IsHard && mode == Mode.Waiting && figure != null && glimpsePoint != null)
        {
            transform.SetPositionAndRotation(glimpsePoint.position, glimpsePoint.rotation);
            figure.SetActive(true);
        }
        Say(firstGlimpse);
        yield return new WaitForSeconds(1.3f);
        if (mode == Mode.Waiting && figure != null) figure.SetActive(false);
        if (glimpseDoor != null) glimpseDoor.Close();
    }

    public void Begin()
    {
        if (mode != Mode.Waiting || StoryFlag.IsSet(doneFlag)) return;
        if (recorder == null) recorder = ActionRecorder.Instance;
        if (recorder == null) { Debug.LogWarning("EchoAI: there is no ActionRecorder in this scene."); return; }

        if (IsHard)
        {
            mode = Mode.Copy;
            lag = startLag;
            cursor = Time.time;          // she starts from where the player is now, a moment later
            copyStart = Time.time;
            idleTimer = Random.Range(10f, 16f);
            appeared = false;
        }
        else
        {
            mode = Mode.Trace;
            cursor = Time.time - traceLag;
            traceTimer = traceSeconds;
        }
    }

    /// <summary>True if a person standing at this spot would be on screen and not hidden by a wall.</summary>
    static bool SeenByPlayer(Vector3 spot)
    {
        var cam = PlayerCamera.Get();
        if (cam == null) return false;
        foreach (float h in new[] { 0.9f, 1.55f })
        {
            Vector3 p = spot + Vector3.up * h;
            Vector3 vp = cam.WorldToViewportPoint(p);
            if (vp.z <= 0f || vp.x < -0.15f || vp.x > 1.15f || vp.y < -0.15f || vp.y > 1.15f) continue;   // off screen
            Vector3 eye = cam.transform.position, d = p - eye;
            if (!Physics.Raycast(eye, d.normalized, d.magnitude - 0.25f, ~0, QueryTriggerInteraction.Ignore)) return true;   // nothing in between
        }
        return false;
    }

    /// <summary>Ends her for good once she has started (call it when the player leaves the Ward).</summary>
    public void MarkDone()
    {
        if (mode == Mode.Waiting) return;   // she never started: nothing to end
        if (GameState.Instance != null) GameState.Instance.MarkCollected(doneFlag);
        if (mode != Mode.Sitting) mode = Mode.Done;
    }

    // ---------------------------------------------------------------- every frame

    void Update()
    {
        if (mode == Mode.Trace) UpdateTrace();
        else if (mode == Mode.Copy) UpdateCopy();
    }

    void UpdateTrace()
    {
        float target = Time.time - traceLag;
        ReplayDoors(cursor, target);
        cursor = target;
        traceTimer -= Time.deltaTime;
        if (traceTimer <= 0f) mode = Mode.Done;
    }

    void UpdateCopy()
    {
        Transform player = recorder.Player;
        if (player == null) return;

        lag = Mathf.Max(minLag, lag - lagShrinkPerSecond * Time.deltaTime);
        float target = Time.time - lag;

        // she steps onto the player's trail only where the player cannot see it happen: the first point of the trail
        // (from where the keyring was taken, forwards) that is out of view or behind a wall and not right beside them.
        // So she never pops in; she is simply there behind them when they turn round.
        if (!appeared)
        {
            if (target < cursor) return;
            ActionRecorder.Pose first = default; bool found = false;
            for (float tt = cursor; tt <= target; tt += 0.1f)
            {
                if (!recorder.TryGetPose(tt, out var p)) continue;
                if (FlatDistance(p.position, player.position) < keepBack + 0.5f) break;     // the trail beyond is too close to the player
                if (!SeenByPlayer(p.position)) { first = p; cursor = tt; found = true; break; }
            }
            if (!found) return;
            transform.position = first.position;
            appeared = true;
            if (figure != null) figure.SetActive(true);
            onCopyStart?.Invoke();
        }

        float next = Mathf.Min(cursor + Time.deltaTime * 1.3f, target);   // she catches up a little faster than real time

        bool moved = false;
        if (recorder.TryGetPose(next, out var pose))
        {
            bool tooClose = FlatDistance(pose.position, player.position) < keepBack;
            if (tooClose && recorder.StillTime > 0.2f)
            {
                next = cursor;          // the player is standing still: she stops behind them
            }
            else
            {
                Vector3 step = pose.position - transform.position; step.y = 0f;
                moved = step.sqrMagnitude > 0.00001f;
                transform.position = pose.position;
                if (moved) transform.rotation = Quaternion.LookRotation(step.normalized, Vector3.up);
            }
        }
        ReplayDoors(cursor, next);
        cursor = next;
        if (animator != null) animator.SetBool("Walking", moved);
        if (!moved) FaceTowards(player.position);

        float dist = FlatDistance(transform.position, player.position);

        // turning back into her
        if (dist < catchRange && recorder.StillTime < 0.25f)
        {
            StartCoroutine(Caught());
            return;
        }

        bool gapGone = lag <= minLag + 0.001f;

        // E-2: she copies the player's pause
        if (!saidPause && recorder.StillTime > 1.5f && Time.time - copyStart > 3f) { saidPause = true; Say(copiesPause); }

        // E-4 / E-5: idle, while she is still well behind (E-4 only in the day room)
        if (!gapGone)
        {
            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f && !IsTalking() && moved)
            {
                Say(dayRoom.Contains(transform.position + Vector3.up) ? dayRoomIdle : idleLine);
                idleTimer = Random.Range(14f, 22f);
            }
        }

        // E-6, E-7, E-8: the gap is gone, so she speaks one beat before the player acts:
        // as they line up on something to use, or as they pause before moving on
        anticipateTimer -= Time.deltaTime;
        if (gapGone && anticipating != null && anticipateIndex < anticipating.Length && anticipateTimer <= 0f && !IsTalking())
        {
            bool aboutToAct = (interactor != null && interactor.Current != null) || recorder.StillTime > 1.5f;
            if (aboutToAct)
            {
                Say(anticipating[anticipateIndex]);
                anticipateIndex++;
                anticipateTimer = 5f;
            }
        }

        // E-9: once she has spoken in her own lag-free way (E-6 and E-7), holding still makes her sit
        if (gapGone && anticipateIndex >= 2 && recorder.StillTime >= stillToSit && dist <= sitRange && !IsTalking())
            StartCoroutine(Sit());
    }

    void ReplayDoors(float from, float to)
    {
        if (to <= from || recorder == null) return;
        foreach (var d in recorder.DoorActionsBetween(from, to))
        {
            if (d.door == null) continue;
            d.door.SetOpen(d.open);
            if (!d.open && mode == Mode.Copy && !saidDoor) { saidDoor = true; Say(copiesDoorClose); }
        }
    }

    // ---------------------------------------------------------------- endings of the encounter

    IEnumerator Sit()
    {
        mode = Mode.Sitting;
        if (animator != null) { animator.SetBool("Walking", false); animator.SetTrigger("Sit"); }
        if (voice != null) voice.Stop();
        if (GameState.Instance != null) GameState.Instance.MarkCollected(doneFlag);
        yield return new WaitForSeconds(2.5f);          // E-9: silence
        Say(quiet);                                      // E-10
        yield return new WaitForSeconds(Length(quiet) + 1.8f);
        Say(lastLine);                                   // E-11
        onSat?.Invoke();
    }

    IEnumerator Caught()
    {
        mode = Mode.Done;
        if (animator != null) animator.SetBool("Walking", false);
        onCaught?.Invoke();
        yield return new WaitForSeconds(0.4f);
        var fader = ScreenFader.Instance;
        if (fader != null)
        {
            fader.FadeTo(1f, 0.6f);
            yield return new WaitForSeconds(1.5f);
        }
        if (!SaveSystem.ReloadLast()) UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    // ---------------------------------------------------------------- helpers

    void Say(Line line)
    {
        if (line == null) return;
        if (voice != null && line.clip != null)
        {
            voice.Stop();
            voice.clip = line.clip;
            voice.spatialBlend = line.closeMic ? 0f : 1f;
            voice.Play();
        }
        if (SubtitleDisplay.Instance != null && !string.IsNullOrEmpty(line.text))
            SubtitleDisplay.Instance.ShowLine("", line.text, Length(line) + 0.8f);
    }

    bool IsTalking() { return voice != null && voice.isPlaying; }

    static float Length(Line line) { return line != null && line.clip != null ? line.clip.length : 2f; }

    static float FlatDistance(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

    void FaceTowards(Vector3 p)
    {
        Vector3 d = p - transform.position; d.y = 0f;
        if (d.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 4f);
    }
}
