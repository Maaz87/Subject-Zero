using UnityEngine;

/// <summary>
/// Turns the player's movement into noise for the NoiseSystem: a footstep every Step Interval while moving.
/// Walking 0.4, sprinting 1.0, crouching 0.1 (noise discipline). Doors the player opens or closes make 0.6.
/// Put one in each scene that has a hearing enemy (it finds the Player by itself).
/// </summary>
public class PlayerNoise : MonoBehaviour
{
    public float walk = 0.4f, sprint = 1.0f, crouch = 0.1f, door = 0.6f;
    public float stepInterval = 0.5f;

    PlayerMove move;
    PlayerCrouch crouchComp;
    float stepTimer;

    void OnEnable()  { Door.PlayerToggled += OnDoor; }
    void OnDisable() { Door.PlayerToggled -= OnDoor; }

    void Start()
    {
        move = FindFirstObjectByType<PlayerMove>();
        if (move != null) crouchComp = move.GetComponent<PlayerCrouch>();
    }

    void Update()
    {
        if (move == null || PlayerState.IsHidden) return;
        if (move.Speed < 0.3f || !move.IsGrounded) { stepTimer = 0f; return; }
        stepTimer += Time.deltaTime;
        if (stepTimer < stepInterval) return;
        stepTimer = 0f;
        float loud = walk;
        if (crouchComp != null && crouchComp.IsCrouching) loud = crouch;
        else if (move.IsSprinting) loud = sprint;
        NoiseSystem.Emit(move.transform.position, loud, true);
    }

    void OnDoor(Door d, bool open)
    {
        NoiseSystem.Emit(d.transform.position, door, true);
    }
}
