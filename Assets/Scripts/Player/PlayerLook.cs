using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Mouse look. Yaw (left/right) turns the Player root, pitch (up/down) tilts CameraRoot.
/// Roll is never touched here: clip-driven camera motion (the opening, head bob) lives on BobPivot.
/// </summary>
[RequireComponent(typeof(PlayerInputs))]
public class PlayerLook : MonoBehaviour
{
    [Header("References")]
    public Transform cameraRoot;          // the CameraRoot child; pitch is applied here

    [Header("Settings")]
    public float sensitivity = 0.15f;     // degrees per pixel of mouse movement
    public float maxPitch = 80f;
    public bool lookEnabled = true;       // the opening sequence turns this off

    PlayerInputs input;
    float pitch;

    void Awake()
    {
        input = GetComponent<PlayerInputs>();
    }

    void OnEnable()
    {
        SetCursorLocked(true);
    }

        void Update()
    {
        if (!lookEnabled) return;

        // Esc frees the mouse, a left click grabs it again (handy while testing in the Editor).
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            SetCursorLocked(false);
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
            && Cursor.lockState != CursorLockMode.Locked)
            SetCursorLocked(true);

        if (Cursor.lockState != CursorLockMode.Locked) return;

        // sensitivity and invert come from Options (sensitivity field kept as the fallback default)
        float degPerPixel = PlayerPrefs.HasKey("SZ_Sens") ? SubjectZeroSettings.LookDegreesPerPixel : sensitivity;
        Vector2 delta = input.Look * degPerPixel;
        if (SubjectZeroSettings.InvertY) delta.y = -delta.y;
        transform.Rotate(0f, delta.x, 0f);
        pitch = Mathf.Clamp(pitch - delta.y, -maxPitch, maxPitch);
        cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    /// <summary>Up/down look angle, carried across a no-fade scene change so the view does not jump.</summary>
    public float Pitch
    {
        get => pitch;
        set { pitch = Mathf.Clamp(value, -maxPitch, maxPitch); if (cameraRoot != null) cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f); }
    }


    static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
