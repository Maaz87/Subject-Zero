using UnityEngine;

/// <summary>
/// Walk and sprint with a CharacterController. Movement is relative to where the player faces.
/// Speed, IsSprinting and IsGrounded are exposed so the Animator bridge can read them later.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInputs))]
public class PlayerMove : MonoBehaviour
{
    [Header("Speeds (meters per second)")]
    public float walkSpeed = 3f;
    public float sprintSpeed = 5f;
    public float acceleration = 20f;
    public float gravity = -20f;

    public bool moveEnabled = true;       // the opening sequence turns this off

    CharacterController controller;
    PlayerInputs input;
    Vector3 horizontal;                   // current horizontal velocity
    float vertical;                       // current vertical velocity

    public float Speed => horizontal.magnitude;
    public bool IsSprinting { get; private set; }
    public bool IsGrounded => controller.isGrounded;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        input = GetComponent<PlayerInputs>();
    }

        void OnDisable()
    {
        horizontal = Vector3.zero;
        IsSprinting = false;
    }


    void Update()
    {
        if (!controller.enabled) return;   // switched off while hiding in a locker

        Vector2 wishInput = moveEnabled ? input.Move : Vector2.zero;

        // Sprint only while moving forward.
        IsSprinting = moveEnabled && input.SprintHeld && wishInput.y > 0.1f;
        float targetSpeed = IsSprinting ? sprintSpeed : walkSpeed;

        Vector3 wish = transform.right * wishInput.x + transform.forward * wishInput.y;
        wish = Vector3.ClampMagnitude(wish, 1f) * targetSpeed;
        horizontal = Vector3.MoveTowards(horizontal, wish, acceleration * Time.deltaTime);

        if (controller.isGrounded && vertical < 0f) vertical = -2f;   // keeps the player stuck to the floor
        vertical += gravity * Time.deltaTime;

        controller.Move((horizontal + Vector3.up * vertical) * Time.deltaTime);
    }
}
