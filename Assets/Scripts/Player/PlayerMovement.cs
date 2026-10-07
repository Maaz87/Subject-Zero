using UnityEngine;
using UnityEngine.InputSystem;

// Moves the player with WASD, sprints with Shift, and applies gravity.
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float sprintSpeed = 5.5f;
    [SerializeField] private float gravity = -20f;

    private CharacterController controller;
    private float verticalVelocity = 0f;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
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

        // 2. Choose walk or sprint speed
        float speed = keyboard.leftShiftKey.isPressed ? sprintSpeed : walkSpeed;

        // 3. Move relative to where the player is facing
        Vector3 direction = transform.right * inputX + transform.forward * inputZ;
        direction = Vector3.ClampMagnitude(direction, 1f); // diagonal is not faster

        // 4. Gravity
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f; // small push keeps the player stuck to the ground
        }
        verticalVelocity += gravity * Time.deltaTime;

        // 5. Apply the movement
        Vector3 velocity = direction * speed;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }
}