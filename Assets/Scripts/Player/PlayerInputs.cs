using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Creates every player input action in code, so no Input Actions asset is needed.
/// Put this on the Player root. The other player scripts read from it.
/// </summary>
public class PlayerInputs : MonoBehaviour
{
    InputAction move, look, sprint, interact, flashlight, reload, throwAction;
    InputAction[] all;

    public Vector2 Move => move.ReadValue<Vector2>();
    public Vector2 Look => look.ReadValue<Vector2>();      // mouse delta, in pixels
    public bool SprintHeld => sprint.IsPressed();
    public bool InteractPressed => interact.WasPressedThisFrame();
    public bool InteractHeld => interact.IsPressed();       // used for "hold E" (opening, endings)
    public bool FlashlightPressed => flashlight.WasPressedThisFrame();
    public bool ReloadPressed => reload.WasPressedThisFrame();
    public bool ThrowPressed => throwAction.WasPressedThisFrame();      // left mouse: throw a held decoy

        void Awake()
    {
        move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2");
        sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
        interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
        flashlight = new InputAction("Flashlight", InputActionType.Button, "<Keyboard>/f");
        reload = new InputAction("Reload", InputActionType.Button, "<Keyboard>/r");
        throwAction = new InputAction("Throw", InputActionType.Button, "<Mouse>/leftButton");

        all = new[] { move, look, sprint, interact, flashlight, reload, throwAction };
    }


    void OnEnable()  { foreach (var a in all) a.Enable(); }
    void OnDisable() { foreach (var a in all) a.Disable(); }
    void OnDestroy() { foreach (var a in all) a.Dispose(); }
}
