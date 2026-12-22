using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Remembers what the player did over the last few seconds: where they stood, which way they faced,
/// and which doors they opened or closed. The Echo reads it to copy the player a moment later.
/// Put one in a scene (the Echo's own object is fine). It finds the player by itself.
/// </summary>
public class ActionRecorder : MonoBehaviour
{
    public static ActionRecorder Instance { get; private set; }

    [Tooltip("How many seconds of the past to keep.")]
    public float keepSeconds = 15f;
    [Tooltip("Slower than this (metres per second) counts as standing still.")]
    public float stillSpeed = 0.2f;

    public struct Pose { public float time; public Vector3 position; public float yaw; }
    public struct DoorAction { public float time; public Door door; public bool open; }

    readonly List<Pose> poses = new List<Pose>();
    readonly List<DoorAction> doorActions = new List<DoorAction>();

    Transform player;
    Vector3 lastPosition;

    /// <summary>Seconds the player has been standing still (0 while moving).</summary>
    public float StillTime { get; private set; }
    public Transform Player => player;

    void Awake()
    {
        Instance = this;
        Door.PlayerToggled += OnDoor;
    }

    void OnDestroy()
    {
        Door.PlayerToggled -= OnDoor;
        if (Instance == this) Instance = null;
    }

    void OnDoor(Door door, bool open)
    {
        doorActions.Add(new DoorAction { time = Time.time, door = door, open = open });
    }

    void Update()
    {
        if (player == null)
        {
            var move = FindFirstObjectByType<PlayerMove>();
            if (move == null) return;
            player = move.transform;
            lastPosition = player.position;
        }

        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 flat = player.position - lastPosition; flat.y = 0f;
        float speed = flat.magnitude / dt;
        lastPosition = player.position;
        if (Time.timeScale > 0f) StillTime = speed < stillSpeed ? StillTime + Time.deltaTime : 0f;

        poses.Add(new Pose { time = Time.time, position = player.position, yaw = player.eulerAngles.y });

        // forget anything older than keepSeconds
        float oldest = Time.time - keepSeconds;
        while (poses.Count > 2 && poses[1].time < oldest) poses.RemoveAt(0);
        while (doorActions.Count > 0 && doorActions[0].time < oldest) doorActions.RemoveAt(0);
    }

    /// <summary>Where the player was at an earlier moment. False if nothing is recorded yet.</summary>
    public bool TryGetPose(float time, out Pose pose)
    {
        pose = new Pose();
        if (poses.Count == 0) return false;
        if (time <= poses[0].time) { pose = poses[0]; return true; }
        for (int i = poses.Count - 1; i > 0; i--)
        {
            if (poses[i - 1].time <= time)
            {
                Pose a = poses[i - 1], b = poses[i];
                float t = Mathf.InverseLerp(a.time, b.time, time);
                pose.time = time;
                pose.position = Vector3.Lerp(a.position, b.position, t);
                pose.yaw = Mathf.LerpAngle(a.yaw, b.yaw, t);
                return true;
            }
        }
        pose = poses[poses.Count - 1];
        return true;
    }

    /// <summary>The doors the player opened or closed between two moments (after 'from', up to 'to').</summary>
    public List<DoorAction> DoorActionsBetween(float from, float to)
    {
        var list = new List<DoorAction>();
        foreach (var d in doorActions) if (d.time > from && d.time <= to) list.Add(d);
        return list;
    }
}
