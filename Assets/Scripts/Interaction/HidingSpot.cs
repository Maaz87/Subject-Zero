using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// A place to hide (a locker). Press E to go in, E or Esc to come out.
/// While inside: the player cannot walk, can still look around, the flashlight is switched off,
/// and enemies cannot see him (PlayerState.IsHidden). If an enemy saw him go in less than
/// 3 seconds ago, the enemy comes to check the locker (see WardenAI).
/// Door motion is an animation, not code: wire On Hide and On Leave in the Inspector
/// (for example Animator.SetTrigger "Close" / "Open", and a creak sound).
/// </summary>
public class HidingSpot : MonoBehaviour, IInteractable, IPromptOptions
{
    [SerializeField] private string prompt = "Hide";
    [SerializeField] private Transform hidePoint;
    [SerializeField] private Transform exitPoint;

    [Header("Inspector events (animations, sounds)")]
    public UnityEvent onHide;
    public UnityEvent onLeave;

    public string Prompt => prompt;
    public string ActionType => "hide";
    public bool AlwaysShowWord => false;

    /// <summary>Where the player stands when hiding (enemies walk here to check the locker).</summary>
    public Vector3 HidePosition => hidePoint != null ? hidePoint.position : transform.position;

    private PlayerMove playerMove;
    private Interactor interactor;
    private CharacterController characterController;
    private Transform playerTransform;

    private bool isHidden;
    private int openedFrame;
    private int leftFrame = -10;

    public void Interact(Interactor who)
    {
        if (isHidden) return;
        if (Time.frameCount <= leftFrame + 1) return;   // the same E press that just let the player out

        // Find the player's parts (some may sit on a parent object)
        interactor = who;
        playerMove = who.GetComponentInParent<PlayerMove>();
        characterController = who.GetComponentInParent<CharacterController>();
        playerTransform = characterController != null ? characterController.transform : who.transform;

        // Stop walking and interacting
        if (playerMove != null) playerMove.moveEnabled = false;
        if (interactor != null) interactor.enabled = false;

        // Switch the flashlight off so the beam cannot give him away
        FlashlightController flashlight = playerTransform.GetComponentInChildren<FlashlightController>();
        if (flashlight == null) flashlight = playerTransform.GetComponent<FlashlightController>();
        if (flashlight != null) flashlight.ForceOff();

        // Move inside. The CharacterController stays off while hidden, so the locker walls
        // cannot push the player back out.
        MovePlayerTo(hidePoint, false);

        // Looking around stays on
        PlayerLook playerLook = playerTransform.GetComponent<PlayerLook>();
        if (playerLook != null) playerLook.lookEnabled = true;

        PlayerState.IsHidden = true;
        PlayerState.CurrentSpot = this;
        PlayerState.HideTime = Time.time;
        openedFrame = Time.frameCount;
        isHidden = true;
        onHide?.Invoke();
    }

    private void Update()
    {
        if (!isHidden) return;

        // Ignore the same E press that opened the locker
        if (Time.frameCount > openedFrame + 1)
        {
            if (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
                Exit();
        }
    }

    /// <summary>Leaves the hiding spot (also used when an enemy pulls the player out).</summary>
    public void Exit()
    {
        if (!isHidden) return;

        MovePlayerTo(exitPoint, true);

        if (playerMove != null) playerMove.moveEnabled = true;
        if (interactor != null) interactor.enabled = true;

        PlayerState.ClearHiding();
        isHidden = false;
        leftFrame = Time.frameCount;
        onLeave?.Invoke();
    }

    private void MovePlayerTo(Transform point, bool controllerOnAfter)
    {
        if (playerTransform == null) return;
        if (characterController != null) characterController.enabled = false;
        if (point != null)
        {
            playerTransform.position = point.position;
            playerTransform.rotation = point.rotation;
        }
        if (characterController != null) characterController.enabled = controllerOnAfter;
    }

    private void OnDestroy()
    {
        // The scene is closing (or reloading after being caught): do not leave the player marked as hidden
        if (isHidden) PlayerState.ClearHiding();
    }
}
