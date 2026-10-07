using UnityEngine;
using UnityEngine.InputSystem;

// Turns the player left/right and tilts the camera up/down with the mouse.
public class PlayerLook : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float maxLookAngle = 85f;

    private float verticalRotation = 0f;

    private void Start()
    {
        // Hide the cursor and lock it to the game window
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        Vector2 mouseDelta = Mouse.current.delta.ReadValue() * mouseSensitivity;

        // Left/right: turn the whole player body
        transform.Rotate(Vector3.up * mouseDelta.x);

        // Up/down: tilt only the camera, and stop it from flipping over
        verticalRotation -= mouseDelta.y;
        verticalRotation = Mathf.Clamp(verticalRotation, -maxLookAngle, maxLookAngle);
        cameraTransform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
    }
}