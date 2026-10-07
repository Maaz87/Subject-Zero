using UnityEngine;
using UnityEngine.InputSystem;

// Press F to turn the flashlight on and off.
public class Flashlight : MonoBehaviour
{
    [SerializeField] private Light flashlight;
    [SerializeField] private bool startsOn = false;

    private void Awake()
    {
        // If the slot was left empty, use the Light under this object
        if (flashlight == null)
        {
            flashlight = GetComponentInChildren<Light>();
        }

        flashlight.enabled = startsOn;
    }

    private void Update()
    {
        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            flashlight.enabled = !flashlight.enabled;
        }
    }
}