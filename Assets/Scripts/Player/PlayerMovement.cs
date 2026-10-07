using UnityEngine;
using UnityEngine.InputSystem;

// Moves the player with WASD, sprints with Shift, crouch-walks slowly, and applies gravity.
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float sprintSpeed = 5.5f;
    [SerializeField] private float crouchSpeed = 1.5f;
    [SerializeField] private float gravity = -20f;

    private CharacterController controller;
    private PlayerCrouch crouch;
    private float verticalVelocity = 0f;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        crouch = GetComponent<PlayerCrouch>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        // 1. Read the WASD keys
        float inputX = 0f;
        float inputZ = 0f;
        if (keyboard.dKey.isPressed) inputX += 1f;
        if (keyboard.aKey.isPressed) inputX -= 1f;
        if (keyboard.wKey.isPressed) inputZ += 1f;
        if (keyboard.sKey.isPressed) inputZ -= 1f;

        // 2. Choose the speed: crouch, sprint, or walk
        float speed = walkSpeed;
        if (crouch != null && crouch.IsCrouching)
        {
            speed = crouchSpeed;
        }
        else if (keyboard.leftShiftKey.isPressed)
        {
            speed = sprintSpeed;
        }

        // 3. Move relative to where the player is facing
        Vector3 direction = transform.right * inputX + transform.forward * inputZ;
        direction = Vector3.ClampMagnitude(direction, 1f); // diagonal is not faster

        // 4. Gravity
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f; // small push keeps the player on the ground
        }
        verticalVelocity += gravity * Time.deltaTime;

        // 5. Apply the movement
        Vector3 velocity = direction * speed;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }
}