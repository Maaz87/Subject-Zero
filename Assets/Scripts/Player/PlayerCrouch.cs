using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Crouch with Left Ctrl or C. Lowers the CharacterController and the camera, slows the player,
/// and will not let the player stand up under a low ceiling.
/// Put it on the Player root next to PlayerMove. It builds its own input, so PlayerInputs is not changed.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerMove))]
public class PlayerCrouch : MonoBehaviour
{
    [Header("References")]
    public Transform cameraRoot;                 // the CameraRoot child

    [Header("Settings")]
    public float standHeight = 1.8f;
    public float crouchHeight = 1.1f;
    public float standCameraY = 1.6f;
    public float crouchCameraY = 0.95f;
    public float crouchSpeed = 1.6f;             // meters per second while crouched
    public float changeSpeed = 6f;               // how fast the height changes
    public bool holdToCrouch = true;             // false = press once to crouch, again to stand
    public LayerMask obstacleMask = ~0;

    CharacterController cc;
    PlayerMove move;
    InputAction crouchAction;
    bool crouching;
    float walk, sprint;

    public bool IsCrouching => crouching;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        move = GetComponent<PlayerMove>();
        walk = move.walkSpeed;
        sprint = move.sprintSpeed;

        crouchAction = new InputAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");
        crouchAction.AddBinding("<Keyboard>/c");
    }

    void OnEnable()  { crouchAction.Enable(); }
    void OnDisable() { crouchAction.Disable(); }
    void OnDestroy() { crouchAction.Dispose(); }

    void Update()
    {
        bool want = crouching;
        if (holdToCrouch) want = crouchAction.IsPressed();
        else if (crouchAction.WasPressedThisFrame()) want = !crouching;

        if (!want && crouching && !CanStand()) want = true;   // low ceiling: stay crouched

        if (want != crouching)
        {
            crouching = want;
            move.walkSpeed = crouching ? crouchSpeed : walk;
            move.sprintSpeed = crouching ? crouchSpeed : sprint;
        }

        float targetHeight = crouching ? crouchHeight : standHeight;
        float h = Mathf.MoveTowards(cc.height, targetHeight, changeSpeed * Time.deltaTime);
        cc.height = h;
        cc.center = new Vector3(0f, h * 0.5f, 0f);

        if (cameraRoot != null)
        {
            float t = Mathf.InverseLerp(crouchHeight, standHeight, h);
            Vector3 p = cameraRoot.localPosition;
            p.y = Mathf.Lerp(crouchCameraY, standCameraY, t);
            cameraRoot.localPosition = p;
        }
    }

    bool CanStand()
    {
        float r = cc.radius;
        Vector3 origin = transform.position + Vector3.up * (crouchHeight - r);
        float distance = standHeight - crouchHeight + 0.05f;
        return !Physics.SphereCast(origin, r * 0.9f, Vector3.up, out _, distance, obstacleMask, QueryTriggerInteraction.Ignore);
    }
}
