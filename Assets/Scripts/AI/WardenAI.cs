using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// The Warden: patrols a waypoint loop, investigates the player's flashlight beam, hunts when the beam hits
/// his face (or the player is very close), and searches before giving up. Catching the player is a soft fail.
/// Setup: a capsule with a NavMeshAgent, this script, and the NavMesh baked. Keep the Warden object UNTICKED
/// in the scene; PowerEvent switches it on (On Restored > Warden GameObject.SetActive).
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class WardenAI : MonoBehaviour
{
    [Header("References")]
    public Transform player;                 // the Player root
    public FlashlightController flashlight;  // on the Player root
    public Transform[] waypoints;            // the patrol loop, in order
    public Transform respawnPoint;           // where the player returns after being caught
    public LayerMask sightMask = ~0;         // what can block his view

    [Header("Speeds (meters per second)")]
    public float patrolSpeed = 1.6f;
    public float investigateSpeed = 2.4f;
    public float huntSpeed = 3.6f;

    [Header("Senses")]
    public float seeBeamRange = 20f;         // he notices the beam within this distance
    public float faceRange = 8f;             // the beam hits his face within this distance: hunt
    public float faceAngle = 20f;
    public float closeRange = 3f;            // he sees you at this distance even without a light
    public float catchRange = 1.2f;
    public float searchSeconds = 6f;
    public float waitAtWaypoint = 1.5f;

    enum State { Patrol, Investigate, Hunt, Search, Caught }
    State state;
    NavMeshAgent agent;
    int wp;
    float timer;
    float lostTimer;
    Vector3 lastSeen;

    public static bool IsPlayerHidden { get; set; }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    void OnEnable()
    {
        EnterPatrol(0);
        IsPlayerHidden = false; // Reset on enable just in case
    }

    Vector3 Eye => transform.position + Vector3.up * 1.6f;

    bool HasLineOfSight()
    {
        if (IsPlayerHidden) return false;
        Vector3 target = player.position + Vector3.up * 1.4f;
        Vector3 d = target - Eye;
        if (Physics.Raycast(Eye, d.normalized, out RaycastHit hit, d.magnitude, sightMask, QueryTriggerInteraction.Ignore))
            return hit.collider.GetComponentInParent<PlayerMove>() != null;
        return true;
    }

    bool BeamSeen()
    {
        if (flashlight == null || !flashlight.IsOn) return false;
        if (Vector3.Distance(transform.position, player.position) > seeBeamRange) return false;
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
        if (state == State.Caught) return;

        // Catching the player
        if (state == State.Hunt && Vector3.Distance(transform.position, player.position) < catchRange)
        {
            StartCoroutine(Caught());
            return;
        }

        switch (state)
        {
            case State.Patrol:
                if (BeamOnFace() || CloseSight()) { EnterHunt(); break; }
                if (BeamSeen()) { EnterInvestigate(); break; }
                if (!agent.pathPending && agent.remainingDistance < 0.4f)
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
                if (HasLineOfSight() && Vector3.Distance(transform.position, player.position) < 25f)
                {
                    lostTimer = 0f;
                    lastSeen = player.position;
                    agent.SetDestination(player.position);
                }
                else
                {
                    lostTimer += Time.deltaTime;
                    if (lostTimer > 3f) EnterSearch();
                }
                break;

            case State.Search:
                if (BeamOnFace() || CloseSight()) { EnterHunt(); break; }
                if (BeamSeen()) { EnterInvestigate(); break; }
                timer -= Time.deltaTime;
                if (timer <= 0f) EnterPatrol(NearestWaypoint());
                break;
        }
    }

    void EnterPatrol(int index)
    {
        state = State.Patrol;
        wp = index;
        agent.speed = patrolSpeed;
        timer = waitAtWaypoint;
        if (waypoints != null && waypoints.Length > 0) agent.SetDestination(waypoints[wp].position);
    }

    void EnterInvestigate()
    {
        state = State.Investigate;
        agent.speed = investigateSpeed;
        lastSeen = player.position;
        agent.SetDestination(lastSeen);
    }

    void EnterHunt()
    {
        state = State.Hunt;
        agent.speed = huntSpeed;
        lostTimer = 0f;
    }

    void EnterSearch()
    {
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

        var fader = ScreenFader.Instance;
        if (fader != null)
        {
            fader.FadeTo(1f, 0.6f);
            yield return new WaitForSeconds(0.9f);
            fader.ShowCard("Back to your room.");
            yield return new WaitForSeconds(2f);
        }

        // send the player back, and the Warden to the start of his loop
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        if (respawnPoint != null) { player.position = respawnPoint.position; player.rotation = respawnPoint.rotation; }
        if (cc != null) cc.enabled = true;

        if (waypoints != null && waypoints.Length > 0)
            agent.Warp(waypoints[0].position);
        agent.isStopped = false;

        if (fader != null)
        {
            fader.ShowCard("");
            fader.FadeTo(0f, 1.2f);
        }
        EnterPatrol(0);
    }
}
