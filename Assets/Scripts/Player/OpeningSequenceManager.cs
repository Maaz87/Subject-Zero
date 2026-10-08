using System.Collections;
using UnityEngine;

public class OpeningSequenceManager : MonoBehaviour
{
    [Header("References")]
    public GameObject player;
    public Transform playerCamera;
    public Light flashlight;

    [Header("Opening Settings")]
    public float upsideDownDuration = 3f;
    public float struggleDuration = 2f;
    public float recoveryDuration = 2.5f;

    private PlayerLook playerLook;
    private PlayerMovement playerMovement;
    private PlayerCrouch playerCrouch;

    private void Start()
    {
        // Get the player's existing scripts
        playerLook = player.GetComponent<PlayerLook>();
        playerMovement = player.GetComponent<PlayerMovement>();
        playerCrouch = player.GetComponent<PlayerCrouch>();

        // Disable player control during the cinematic
        if (playerLook != null)
            playerLook.enabled = false;

        if (playerMovement != null)
            playerMovement.enabled = false;

        if (playerCrouch != null)
            playerCrouch.enabled = false;

        if (flashlight != null)
            flashlight.enabled = false;

        // Start the opening sequence
        StartCoroutine(PlayOpeningSequence());
    }

    private IEnumerator PlayOpeningSequence()
    {
        // Start upside down
        playerCamera.localRotation = Quaternion.Euler(0f, 0f, 180f);

        // Wait while the player wakes up
        yield return new WaitForSeconds(upsideDownDuration);

        // Small struggling movement
        float timer = 0f;

        while (timer < struggleDuration)
        {
            timer += Time.deltaTime;

            float shake = Mathf.Sin(timer * 8f) * 4f;

            playerCamera.localRotation =
                Quaternion.Euler(shake, 0f, 180f);

            yield return null;
        }

        // Slowly return camera to normal
        Quaternion startRotation = playerCamera.localRotation;
        Quaternion targetRotation = Quaternion.identity;

        timer = 0f;

        while (timer < recoveryDuration)
        {
            timer += Time.deltaTime;

            float progress = timer / recoveryDuration;

            // Smooth rotation
            progress = Mathf.SmoothStep(0f, 1f, progress);

            playerCamera.localRotation =
                Quaternion.Slerp(startRotation, targetRotation, progress);

            yield return null;
        }

        // Make absolutely sure camera is upright
        playerCamera.localRotation = Quaternion.identity;

        // Give control back to player
        if (playerLook != null)
            playerLook.enabled = true;

        if (playerMovement != null)
            playerMovement.enabled = true;

        if (playerCrouch != null)
            playerCrouch.enabled = true;

        Debug.Log("Opening sequence completed.");
    }
}