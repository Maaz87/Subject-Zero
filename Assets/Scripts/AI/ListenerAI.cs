using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// The Listener (Subject 2's Residue, basement, Hard only). Blind: he never sees you or your light.
/// He hears noises from the NoiseSystem: a noise of loudness L is heard within L x Hear Radius metres.
/// Patrol: walks his points, counting steps in a whisper (L-1). Investigate: goes to the loudest recent
/// noise (L-3, or L-4 for a thrown decoy), tilts his head and listens; nothing there (L-5).
/// Hunt: the player's own noise close by; he follows each new sound. Caught: soft fail like the Warden (L-6).
/// Lost: back to patrol (L-10, then L-2). Put a DifficultyGate on him with only "On Hard" ticked.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class ListenerAI : MonoBehaviour
{
    [System.Serializable] public class Line { public string id; public AudioClip clip; [TextArea] public string text; }

    public Transform[] patrolPoints;
    public Animator animator;              // bool Walking, trigger Listen
    public AudioSource voice;              // close whisper, 3D

    [Header("Hearing")]
    public float hearRadius = 14f;
    public float huntRange = 5f;           // a player noise this close starts the hunt
    public float catchRange = 1.1f;
    public float listenSeconds = 3f;
    public float loseAfter = 4f;

    [Header("Speeds")]
    public float patrolSpeed = 1.1f, investigateSpeed = 1.8f, huntSpeed = 3.2f;

    [Header("Lines (TTS placeholders, subtitled)")]
    public Line counting, quiet, whosThere, there, nothingThere, caught, kitchen, lost;
    [Tooltip("L-7, said instead of the kitchen line every other time a very loud noise is close.")]
    public Line home;
    bool saidKitchenLast;
    public float countEvery = 14f;

    public UnityEvent onCaught;

    enum State { Patrol, Investigate, Listen, Hunt, Caught }
    State state;
    NavMeshAgent agent;
    int wp;
    float timer, countTimer, lastPlayerNoise = -99f;
    Vector3 target;
    bool targetIsDecoy, saidWhosThere;
    Transform player;

    void Awake() { agent = GetComponent<NavMeshAgent>(); }
    void OnEnable() { NoiseSystem.Heard += OnNoise; }
    void OnDisable() { NoiseSystem.Heard -= OnNoise; }

    void Start()
    {
        var pm = FindFirstObjectByType<PlayerMove>();
        if (pm != null) player = pm.transform;
        countTimer = 3f;
        EnterPatrol();
    }

    void OnNoise(Vector3 pos, float loud, bool byPlayer)
    {
        if (state == State.Caught || !isActiveAndEnabled) return;
        float d = Vector3.Distance(transform.position, pos);
        if (d > loud * hearRadius) return;
        if (byPlayer)
        {
            lastPlayerNoise = Time.time;
            if (d < huntRange) { if (state != State.Hunt) EnterHunt(); target = pos; agent.SetDestination(pos); return; }
            if (state == State.Hunt) { target = pos; agent.SetDestination(pos); return; }
        }
        if (state == State.Hunt) return;
        if (loud >= 0.95f && d < 6f)
        {
            bool useHome = saidKitchenLast && home != null && home.clip != null;
            Say(useHome ? home : kitchen); saidKitchenLast = !useHome;
        }
        EnterInvestigate(pos, !byPlayer);
    }

    void Update()
    {
        if (animator != null) animator.SetBool("Walking", agent.velocity.magnitude > 0.2f);
        if (state == State.Caught || player == null) return;

        if ((state == State.Hunt || state == State.Investigate) && !PlayerState.IsHidden &&
            Vector3.Distance(transform.position, player.position) < catchRange)
        {
            StartCoroutine(Caught());
            return;
        }

        switch (state)
        {
            case State.Patrol:
                countTimer -= Time.deltaTime;
                if (countTimer <= 0f) { Say(counting); countTimer = countEvery; }
                if (!agent.pathPending && agent.remainingDistance < 0.4f)
                {
                    timer -= Time.deltaTime;
                    if (timer <= 0f) { wp = (wp + 1) % patrolPoints.Length; agent.SetDestination(patrolPoints[wp].position); timer = 2f; }
                }
                break;
            case State.Investigate:
                if (!agent.pathPending && agent.remainingDistance < 0.7f) EnterListen();
                break;
            case State.Listen:
                timer -= Time.deltaTime;
                if (timer <= 0f) { if (targetIsDecoy) Say(nothingThere); else Say(quiet); EnterPatrol(); }
                break;
            case State.Hunt:
                if (Time.time - lastPlayerNoise > loseAfter) { Say(lost); EnterListen(); }
                break;
        }
    }

    void EnterPatrol()
    {
        state = State.Patrol;
        agent.speed = patrolSpeed;
        saidWhosThere = false;
        if (patrolPoints != null && patrolPoints.Length > 0) agent.SetDestination(patrolPoints[wp].position);
        timer = 2f;
    }

    void EnterInvestigate(Vector3 pos, bool decoy)
    {
        if (state == State.Patrol || state == State.Listen)
        {
            if (decoy) Say(there);
            else if (!saidWhosThere) { Say(whosThere); saidWhosThere = true; }
        }
        state = State.Investigate;
        target = pos; targetIsDecoy = decoy;
        agent.speed = investigateSpeed;
        agent.SetDestination(pos);
    }

    void EnterListen()
    {
        state = State.Listen;
        agent.ResetPath();
        timer = listenSeconds;
        if (animator != null) animator.SetTrigger("Listen");
    }

    void EnterHunt()
    {
        state = State.Hunt;
        agent.speed = huntSpeed;
    }

    IEnumerator Caught()
    {
        state = State.Caught;
        agent.ResetPath();
        Say(caught);
        onCaught?.Invoke();
        yield return new WaitForSeconds(1.2f);
        var fader = ScreenFader.Instance;
        if (fader != null) { fader.FadeTo(1f, 0.6f); yield return new WaitForSeconds(1.5f); }
        if (!SaveSystem.ReloadLast()) UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    void Say(Line line)
    {
        if (line == null || voice == null || line.clip == null) return;
        if (voice.isPlaying && line != caught) return;
        voice.clip = line.clip;
        voice.Play();
        if (SubtitleDisplay.Instance != null && !string.IsNullOrEmpty(line.text))
            SubtitleDisplay.Instance.ShowLine("", line.text, line.clip.length + 0.6f);
    }
}
