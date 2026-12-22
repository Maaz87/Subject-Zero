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

    [Header("Hanging upside down (the wake-up)")]
    public float hangYawLimit = 30f;      // left/right, applied to CameraRoot so the body stays facing the tray
    public float hangUpLimit = 75f;       // towards the feet, the chain and the ceiling
    public float hangDownLimit = 30f;     // towards the floor

    PlayerInputs input;
    float pitch, hangYaw;
    bool hanging, easing;

    /// <summary>Set by the opening while the player hangs: the view is rolled 180, so both mouse axes are flipped
    /// to feel natural, and yaw turns only the head. Turning it off eases the head back to straight ahead.</summary>
    public bool Hanging { get => hanging; set => hanging = value; }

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
        if (!hanging && easing && cameraRoot != null)
        {
            // back to straight ahead after hanging (about a third of a second)
            hangYaw = Mathf.MoveTowards(hangYaw, 0f, 120f * Time.deltaTime);
            pitch = Mathf.MoveTowards(pitch, 0f, 120f * Time.deltaTime);
            cameraRoot.localRotation = Quaternion.Euler(pitch, hangYaw, 0f);
            if (hangYaw == 0f && pitch == 0f) easing = false;
        }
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
        if (hanging)
        {
            easing = true;
            hangYaw = Mathf.Clamp(hangYaw - delta.x, -hangYawLimit, hangYawLimit);
            pitch = Mathf.Clamp(pitch + delta.y, -hangUpLimit, hangDownLimit);
            cameraRoot.localRotation = Quaternion.Euler(pitch, hangYaw, 0f);
            return;
        }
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
