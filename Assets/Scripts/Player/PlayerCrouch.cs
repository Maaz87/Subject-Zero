using UnityEngine;
using UnityEngine.InputSystem;

// Hold Ctrl (or C) to crouch. The player gets shorter and the camera lowers.
// The player stays crouched if there is a ceiling above when the key is released.
[RequireComponent(typeof(CharacterController))]
public class PlayerCrouch : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float standingHeight = 2f;
    [SerializeField] private float crouchHeight = 1.2f;
    [SerializeField] private float standingCameraY = 0.7f;
    [SerializeField] private float crouchCameraY = 0f;
    [SerializeField] private float transitionSpeed = 8f;

    // Other scripts (like PlayerMovement) read this to know if we are crouching
    public bool IsCrouching { get; private set; }

    private CharacterController controller;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        // If the camera slot was left empty, use the camera under the Player
        if (cameraTransform == null)
        {
            cameraTransform = GetComponentInChildren<Camera>().transform;
        }
    }

    private void Update()
    {
        bool crouchKeyHeld = Keyboard.current.leftCtrlKey.isPressed
                          || Keyboard.current.cKey.isPressed;

        // 1. Decide if we are crouching
        if (crouchKeyHeld)
        {
            IsCrouching = true;
        }
        else if (!HasCeilingAbove())
        {
            IsCrouching = false; // only stand up if there is room
        }

        // 2. Pick the target values
        float targetHeight = IsCrouching ? crouchHeight : standingHeight;
        float targetCameraY = IsCrouching ? crouchCameraY : standingCameraY;
        float step = transitionSpeed * Time.deltaTime;

        // 3. Smoothly change the body height (feet stay on the ground)
        controller.height = Mathf.Lerp(controller.height, targetHeight, step);
        controller.center = new Vector3(0f, -(standingHeight - controller.height) / 2f, 0f);

        // 4. Smoothly move the camera down or up
        Vector3 cameraPosition = cameraTransform.localPosition;
        cameraPosition.y = Mathf.Lerp(cameraPosition.y, targetCameraY, step);
        cameraTransform.localPosition = cameraPosition;
    }

    // Shoots a ray upward from the top of the player to check for a ceiling
    private bool HasCeilingAbove()
    {
        Vector3 top = transform.position + controller.center + Vector3.up * (controller.height / 2f);
        float checkDistance = standingHeight - controller.height + 0.1f;
        return Physics.Raycast(top, Vector3.up, checkDistance, ~0, QueryTriggerInteraction.Ignore);
    }
}