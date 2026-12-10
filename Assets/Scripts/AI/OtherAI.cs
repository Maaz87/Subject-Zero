using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// The Other (Act 3, every difficulty). It is Callum's own memory: being caught never kills, it plays a memory flash.
/// Chase: follows the player on the NavMesh, a little slower than a sprint so it is fair; the longer it goes
/// without catching him the closer it gets to sprint speed. A catch plays the next flash, then it falls back
/// and starts again. When the chase flashes have all been seen, On Chase Over fires (the confrontation).
/// Wait: stands where it is told and faces the player; it never blocks movement (it has no collider).
/// Walking/running are the Animator's bools; Merge and Thin are Animator triggers used by the endings.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class OtherAI : MonoBehaviour
{
    [System.Serializable] public class Line { public string id; public AudioClip clip; [TextArea] public string text; }

    public Animator animator;
    public AudioSource voice;
    public FlashSequence flashes;
    public Transform[] fallbackPoints;     // where it goes after a catch (the farthest from the player)

    [Header("Chase")]
    public float baseSpeed = 3.7f;
    public float catchUpPerSecond = 0.035f;
    public float maxSpeed = 5.2f;
    public float catchRange = 1.25f;
    public float pauseAfterCatch = 4f;

    [Header("Barks (TTS placeholders)")]
    public Line firstSight;                // O-1
    public Line[] midChase;                // O-2, O-3
    public Line[] closeBehind;             // O-4..O-7
    public float barkGap = 9f;

    public UnityEvent onChaseOver;

    enum State { Idle, Chase, Recover, Wait }
    State state = State.Idle;
    NavMeshAgent agent;
    Transform player;
    float sinceCatch, lastBark = -99f, chaseTime;
    int midIndex;
    bool saidFirst;
    Transform facing;

    void Awake() { agent = GetComponent<NavMeshAgent>(); }

    void Start()
    {
        var pm = FindFirstObjectByType<PlayerMove>();
        if (pm != null) player = pm.transform;
    }

    public void BeginChase()
    {
        if (state == State.Chase || state == State.Wait) return;
        if (flashes != null && flashes.ChaseFlashesDone) { onChaseOver?.Invoke(); return; }
        gameObject.SetActive(true);
        state = State.Chase; sinceCatch = 0f; chaseTime = 0f;
        agent.isStopped = false;
        if (!saidFirst) { saidFirst = true; Say(firstSight); }
    }

    /// <summary>Walk to a point and stand there facing the player (confrontation, endings).</summary>
    public void WaitAt(Transform point)
    {
        gameObject.SetActive(true);
        state = State.Wait;
        agent.isStopped = false;
        agent.speed = 1.4f;
        agent.SetDestination(point.position);
        facing = null;
    }

    /// <summary>Walk to a point and face the way the point faces (ending 3: by the lamp, back turned).</summary>
    public void StandAt(Transform point)
    {
        WaitAt(point);
        facing = point;
    }

    public void WalkToPlayer()
    {
        state = State.Wait;
        agent.isStopped = false; agent.speed = 1.2f; agent.stoppingDistance = 0.9f;
        if (player != null) agent.SetDestination(player.position);
    }

    public bool Arrived => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.15f;

    public void PlayTrigger(string t) { if (animator != null) animator.SetTrigger(t); }

    void Update()
    {
        if (animator != null)
        {
            float v = agent.velocity.magnitude;
            animator.SetBool("Walking", v > 0.2f && v <= 2.6f);
            animator.SetBool("Running", v > 2.6f);
        }
        if (player == null) return;

        if (state == State.Wait)
        {
            if (Arrived)
            {
                Vector3 look = facing != null ? facing.forward : player.position - transform.position;
                look.y = 0;
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 4f * Time.deltaTime);
            }
            return;
        }
        if (state != State.Chase) return;

        sinceCatch += Time.deltaTime; chaseTime += Time.deltaTime;
        agent.speed = Mathf.Min(maxSpeed, baseSpeed + Mathf.Max(0f, sinceCatch - 12f) * catchUpPerSecond);
        agent.SetDestination(player.position);
        float d = Vector3.Distance(transform.position, player.position);

        if (Time.time - lastBark > barkGap)
        {
            if (d < 4f && closeBehind.Length > 0) Say(closeBehind[Random.Range(0, closeBehind.Length)]);
            else if (chaseTime > 10f && midIndex < midChase.Length) Say(midChase[midIndex++]);
        }

        if (d < catchRange && !PlayerState.IsHidden && (flashes == null || !flashes.Playing)) StartCoroutine(Caught());
    }

    IEnumerator Caught()
    {
        state = State.Recover;
        agent.isStopped = true;
        int n = flashes != null ? flashes.NextChaseFlash() : 0;
        if (n != 0) { flashes.PlayNumbers(n); yield return null; while (flashes.Playing) yield return null; }
        // fall back to the point farthest from the player, out of sight
        Transform best = null; float far = -1f;
        foreach (var p in fallbackPoints) { float dd = Vector3.Distance(p.position, player.position); if (dd > far) { far = dd; best = p; } }
        if (best != null) agent.Warp(best.position);
        if (flashes == null || flashes.ChaseFlashesDone) { state = State.Idle; onChaseOver?.Invoke(); yield break; }
        yield return new WaitForSeconds(pauseAfterCatch);
        state = State.Chase; sinceCatch = 0f;
        agent.isStopped = false;
    }

    void Say(Line l)
    {
        if (l == null) return;
        lastBark = Time.time;
        if (voice != null && l.clip != null) voice.PlayOneShot(l.clip);
        if (SubtitleDisplay.Instance != null) SubtitleDisplay.Instance.ShowLine("The Other", l.text, l.clip != null ? l.clip.length + 0.5f : 2.5f);
    }
}
