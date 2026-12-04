using UnityEngine;
using UnityEngine.InputSystem;

public class HidingSpot : MonoBehaviour, IInteractable, IPromptOptions
{
    [SerializeField] private string prompt = "Hide";
    [SerializeField] private Transform hidePoint;
    [SerializeField] private Transform exitPoint;

    public string Prompt => prompt;
    public string ActionType => "hide";
    public bool AlwaysShowWord => false;

    private PlayerMove playerMove;
    private Interactor interactor;
    private CharacterController characterController;
    private Transform playerTransform;

    private bool isHidden;
    private int openedFrame;

    public void Interact(Interactor who)
    {
        if (isHidden) return;

        // Store references
        interactor = who;
        playerMove = who.GetComponent<PlayerMove>();
        characterController = who.GetComponent<CharacterController>();
        playerTransform = who.transform;

        // Handle cases where components might be on parent (common in some FPS setups)
        if (playerMove == null) playerMove = who.GetComponentInParent<PlayerMove>();
        if (characterController == null) characterController = who.GetComponentInParent<CharacterController>();
        if (characterController != null) playerTransform = characterController.transform;

        // Disable movement and interaction
        if (playerMove != null) playerMove.moveEnabled = false;
        if (interactor != null) interactor.enabled = false;

        // Temporarily toggle CharacterController to set position (prevents Move logs on inactive controller)
        if (characterController != null) characterController.enabled = false;
        if (hidePoint != null)
        {
            playerTransform.position = hidePoint.position;
            playerTransform.rotation = hidePoint.rotation;
        }
        if (characterController != null) characterController.enabled = true;

        // Keep look enabled (allow player to look around while hidden)
        PlayerLook playerLook = who.GetComponent<PlayerLook>();
        if (playerLook == null) playerLook = who.GetComponentInParent<PlayerLook>();
        if (playerLook != null) playerLook.lookEnabled = true;

        // Set state
        WardenAI.IsPlayerHidden = true;
        openedFrame = Time.frameCount;
        isHidden = true;
    }

    private void Update()
    {
        if (!isHidden) return;

        // Same-frame press guard
        if (Time.frameCount > openedFrame + 1)
        {
            // Exit on E or Escape
            if (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Exit();
            }
        }
    }

    private void Exit()
    {
        // Temporarily toggle CharacterController to set position
        if (characterController != null) characterController.enabled = false;
        if (exitPoint != null)
        {
            playerTransform.position = exitPoint.position;
            playerTransform.rotation = exitPoint.rotation;
        }
        if (characterController != null) characterController.enabled = true;

        // Re-enable movement and interaction
        if (playerMove != null) playerMove.moveEnabled = true;
        if (interactor != null) interactor.enabled = true;

        // Clear state
        WardenAI.IsPlayerHidden = false;
        isHidden = false;
    }
}
