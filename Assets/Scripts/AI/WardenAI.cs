using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// The Warden: patrols a waypoint loop, investigates the player's flashlight beam, hunts when the beam hits
/// his face (or the player is very close), and searches before giving up. Catching the player is a soft fail.
/// Drives the child Animator Controller via Speed, IsChasing, IsInvestigating, and Attack.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class WardenAI : MonoBehaviour
{
    [Header("References")]
    public Transform player;                 // the Player root
    public FlashlightController flashlight;  // on the Player root
    public Animator animator;                // on Warden_rigged (auto-found if empty)
    public Transform[] waypoints;            // starting patrol loop (Main Hub only)
    public Transform[] fullWaypoints;        // expanded patrol loop (Main Hub + Records Room)
    public Transform respawnPoint;           // where the player returns after being caught
    public LayerMask sightMask = ~0;         // what can block his view

    [Header("Speeds (meters per second)")]
    public float patrolSpeed = 1.6f;
    public float investigateSpeed = 2.4f;
    public float huntSpeed = 3.6f;

    [Header("Senses")]
    public float seeBeamRange = 20f;         // he notices the beam within this distance
    public float beamAngle = 35f;            // cone angle in which he notices the light beam

    public float faceRange = 8f;             // the beam hits his face within this distance: hunt
    public float faceAngle = 20f;
    public float closeRange = 3f;            // he sees you at this distance even without a light
    public float catchRange = 1.2f;
    public float searchSeconds = 6f;
    public float waitAtWaypoint = 1.5f;
    [Tooltip("If he saw you less than this many seconds before you hid, he comes to check the locker.")]
    public float lockerCheckWindow = 3f;

    [Header("Events (hook voice lines, sounds, lights here in the Inspector)")]
    public UnityEvent onBeamNoticed;         // starts investigating your flashlight beam
    public UnityEvent onSpotted;             // starts hunting you
    public UnityEvent onLostYou;             // starts searching where he last saw you
    public UnityEvent onGaveUp;              // goes back to patrol after searching
    public UnityEvent onCaught;              // catches you

    enum State { Patrol, Investigate, Hunt, Search, CheckLocker, Caught }
    State state;
    NavMeshAgent agent;
    int wp;
    float timer;
    float lostTimer;
    Vector3 lastSeen;
    float lastSawTime = -100f;          // Time.time when he last had the player in sight
    HidingSpot spotToCheck;             // the locker he saw the player climb into

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int ChasingId = Animator.StringToHash("IsChasing");
    static readonly int InvestigatingId = Animator.StringToHash("IsInvestigating");
    static readonly int AttackId = Animator.StringToHash("Attack");
    readonly HashSet<int> animParams = new HashSet<int>();

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            foreach (var p in animator.parameters)
                animParams.Add(p.nameHash);
        }

        // Difficulty: faster and sharper-eyed on Hard, slower on Easy (the story never changes)
        float speed = Difficulty.WardenSpeedMultiplier;
        patrolSpeed *= speed;
        investigateSpeed *= speed;
        huntSpeed *= speed;
        float sight = Difficulty.WardenSightMultiplier;
        seeBeamRange *= sight;
        faceRange *= sight;
    }

    void OnEnable()
    {
        EnterPatrol(0);
    }

    Vector3 Eye => transform.position + Vector3.up * 1.6f;

    bool HasLineOfSight()
    {
        if (PlayerState.IsHidden) return false;
        Vector3 target = player.position + Vector3.up * 1.4f;
        Vector3 d = target - Eye;
        if (Physics.Raycast(Eye, d.normalized, out RaycastHit hit, d.magnitude, sightMask, QueryTriggerInteraction.Ignore))
            return hit.collider.GetComponentInParent<PlayerMove>() != null;
        return true;
    }

      bool BeamSeen()
    {
        if (flashlight == null || !flashlight.IsOn || flashlight.beam == null) return false;
        var beam = flashlight.beam.transform;
        Vector3 toWarden = Eye - beam.position;
        if (toWarden.magnitude > seeBeamRange) return false;
        if (Vector3.Angle(beam.forward, toWarden) > beamAngle) return false;
        return HasLineOfSight();
    }


    bool BeamOnFace()
    {
        if (!BeamSeen()) return false;
        var beam = flashlight.beam.transform;
        Vector3 toFace = Eye - beam.position;
        return toFace.magnitude < faceRange && Vector3.Angle(beam.forward, toFace) < faceAngle;
    }

    bool CloseSight()
    {
        return Vector3.Distance(transform.position, player.position) < closeRange && HasLineOfSight();
    }

    void Update()
    {
        UpdateAnimator();

        if (state == State.Caught) return;

        // Catching the player
        if (state == State.Hunt && !PlayerState.IsHidden && Vector3.Distance(transform.position, player.position) < catchRange)
        {
            StartCoroutine(Caught());
            return;
        }

        switch (state)
        {
            case State.Patrol:
                if (BeamOnFace() || CloseSight()) { EnterHunt(); break; }
                if (BeamSeen()) { EnterInvestigate(); break; }
                if (waypoints != null && waypoints.Length > 0 && !agent.pathPending && agent.remainingDistance < 0.4f)
                {
                    timer -= Time.deltaTime;
                    if (timer <= 0f) EnterPatrol((wp + 1) % waypoints.Length);
                }
                break;

            case State.Investigate:
                if (BeamOnFace() || CloseSight()) { EnterHunt(); break; }
                if (BeamSeen()) { lastSeen = player.position; agent.SetDestination(lastSeen); }
                if (!agent.pathPending && agent.remainingDistance < 0.6f) EnterSearch();
                break;

            case State.Hunt:
                // He saw you climb into a locker: he comes to check it (the soft fail)
                if (PlayerState.IsHidden && PlayerState.CurrentSpot != null &&
                    PlayerState.HideTime - lastSawTime < lockerCheckWindow)
                {
                    EnterCheckLocker(PlayerState.CurrentSpot);
                    break;
                }
                if (HasLineOfSight() && Vector3.Distance(transform.position, player.position) < 25f)
                {
                    lostTimer = 0f;
                    lastSawTime = Time.time;
                    lastSeen = player.position;
                    agent.SetDestination(player.position);
                }
                else
                {
                    lostTimer += Time.deltaTime;
                    if (lostTimer > 3f) EnterSearch();
                }
                break;

            case State.CheckLocker:
                if (!PlayerState.IsHidden) { EnterHunt(); break; }   // you came out before he got there
                if (Vector3.Distance(transform.position, spotToCheck.HidePosition) < catchRange + 0.8f)
                {
                    spotToCheck.Exit();
                    StartCoroutine(Caught());
                }
                break;

            case State.Search:
                if (BeamOnFace() || CloseSight()) { EnterHunt(); break; }
                if (BeamSeen()) { EnterInvestigate(); break; }
                timer -= Time.deltaTime;
                if (timer <= 0f) { onGaveUp?.Invoke(); EnterPatrol(NearestWaypoint()); }
                break;
        }
    }

    void UpdateAnimator()
    {
        if (animator == null) return;

        float currentSpeed = agent.isStopped ? 0f : agent.velocity.magnitude;
        bool isSearchingStopped = state == State.Search && !agent.pathPending && agent.remainingDistance < 0.6f;

        if (animParams.Contains(SpeedId))
            animator.SetFloat(SpeedId, currentSpeed, 0.1f, Time.deltaTime);

        if (animParams.Contains(ChasingId))
            animator.SetBool(ChasingId, state == State.Hunt);

        if (animParams.Contains(InvestigatingId))
            animator.SetBool(InvestigatingId, state == State.Investigate || isSearchingStopped);
    }

    void EnterPatrol(int index)
    {
        state = State.Patrol;
        wp = index;
        agent.speed = patrolSpeed;
        timer = waitAtWaypoint;
        if (waypoints != null && waypoints.Length > 0) agent.SetDestination(waypoints[wp].position);
    }

    public void UnlockFullPatrol()
    {
        if (fullWaypoints != null && fullWaypoints.Length > 0)
        {
            waypoints = fullWaypoints;
            EnterPatrol(NearestWaypoint());
        }
    }

    /// <summary>He heard something there (the fuse going in): walk over and look. Call from an Inspector event.</summary>
    public void InvestigateNoise(Transform where)
    {
        if (where == null || state == State.Hunt || state == State.Caught) return;
        if (state != State.Investigate) onBeamNoticed?.Invoke();
        state = State.Investigate;
        agent.speed = investigateSpeed;
        lastSeen = where.position;
        agent.SetDestination(lastSeen);
    }

    void EnterInvestigate()
    {
        if (state != State.Investigate) onBeamNoticed?.Invoke();
        state = State.Investigate;
        agent.speed = investigateSpeed;
        lastSeen = player.position;
        agent.SetDestination(lastSeen);
    }

    void EnterHunt()
    {
        if (state != State.Hunt) onSpotted?.Invoke();
        state = State.Hunt;
        lastSawTime = Time.time;
        agent.speed = huntSpeed;
        lostTimer = 0f;
    }

    void EnterCheckLocker(HidingSpot spot)
    {
        state = State.CheckLocker;
        spotToCheck = spot;
        agent.speed = investigateSpeed;
        agent.SetDestination(spot.HidePosition);
    }

    void EnterSearch()
    {
        if (state != State.Search) onLostYou?.Invoke();
        state = State.Search;
        agent.speed = patrolSpeed;
        agent.SetDestination(lastSeen);
        timer = searchSeconds;
    }

    int NearestWaypoint()
    {
        int best = 0;
        float bestD = float.MaxValue;
        for (int i = 0; i < waypoints.Length; i++)
        {
            float d = Vector3.Distance(transform.position, waypoints[i].position);
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

       IEnumerator Caught()
    {
        state = State.Caught;
        agent.isStopped = true;
        PlayerState.ClearHiding();
        onCaught?.Invoke();

        // Turn toward player and trigger Attack animation
        if (player != null)
        {
            Vector3 lookDir = player.position - transform.position;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(lookDir);
        }
        if (animator != null && animParams.Contains(AttackId))
            animator.SetTrigger(AttackId);

        yield return new WaitForSeconds(0.5f);

        var fader = ScreenFader.Instance;
        if (fader != null)
        {
            fader.FadeTo(1f, 0.6f);
            yield return new WaitForSeconds(0.9f);
            fader.ShowCard("Back to your room.");
            yield return new WaitForSeconds(2f);
            fader.ShowCard("");
        }

        // Reload from last checkpoint if saved; otherwise restart the scene cleanly
        if (!SaveSystem.ReloadLast())
        {
            SaveSystem.NewGame();
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (SceneLoader.Instance != null)
                SceneLoader.Instance.Load(currentScene, "");
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene(currentScene);
        }
    }

}
