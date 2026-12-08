using System;
using UnityEngine;

/// <summary>
/// The flashlight: pickup state, on/off, charge that drains, spare batteries and the swap.
/// Put this on the Player root. Drag the Spot Light (FlashlightLight) into Beam.
/// Tune the beam in the Inspector on the Spot Light itself (Range, Spot Angle, Intensity):
/// the script reads those values at start and only scales them when the charge is low.
/// </summary>
[RequireComponent(typeof(PlayerInputs))]
public class FlashlightController : MonoBehaviour
{
    [Header("References")]
    public Light beam;                       // the Spot Light under FlashlightHolder

    [Header("Charge rules")]
    public float startCharge = 70f;          // percent when first picked up
    public float drainPerSecond = 0.4f;      // percent per second while on (full charge = about 4 minutes)
    public float batteryRestore = 50f;       // percent each battery gives
    public int maxBatteries = 3;
    public float swapTime = 1.2f;            // seconds the swap takes
    public float notNeededAbove = 90f;       // swap refused at or above this charge
    public float flickerBelow = 25f;
    public float dimBelow = 10f;

    [Header("State (watch it while playing)")]
    [SerializeField] bool hasFlashlight;
    [SerializeField] bool isOn;
    [SerializeField] float charge;
    [SerializeField] int batteries;

    public bool HasFlashlight => hasFlashlight;
    public bool IsOn => isOn && !swapping;
    public float Charge => charge;
    public int Batteries => batteries;

    public event Action Changed;             // the HUD listens to this
    public event Action<string> Message;     // short hints, e.g. "Not needed yet"

    PlayerInputs input;
    float baseIntensity, baseRange;
    bool swapping;
    float swapTimer;
    float flickerTimer, flickerFactor = 1f;

    void Awake()
    {
        input = GetComponent<PlayerInputs>();
        baseIntensity = beam.intensity;
        baseRange = beam.range;
        beam.enabled = false;
    }

    void Update()
    {
        if (!hasFlashlight) return;

        if (input.FlashlightPressed && !swapping) Toggle();
        if (input.ReloadPressed && !swapping) StartSwap();

        if (swapping)
        {
            swapTimer -= Time.deltaTime;
            if (swapTimer <= 0f) FinishSwap();
        }
        else if (isOn)
        {
            charge -= drainPerSecond * Time.deltaTime;
            if (charge <= 0f)
            {
                charge = 0f;
                isOn = false;
                Message?.Invoke("The light died");
                Changed?.Invoke();
            }
        }

        ApplyBeam();
    }

    // ---- called by pickups ----

    public void Acquire()
    {
        hasFlashlight = true;
        charge = startCharge;
        Message?.Invoke("Press F to switch on");
        Changed?.Invoke();
    }

    public bool TryAddBattery()
    {
        if (batteries >= maxBatteries)
        {
            Message?.Invoke("You can't carry more");
            return false;
        }
        batteries++;
        Message?.Invoke("Battery taken");
        Changed?.Invoke();
        return true;
    }

    // ---- called by hiding spots, the Warden catch, etc. ----

    public void ForceOff()
    {
        if (!isOn) return;
        isOn = false;
        Changed?.Invoke();
    }

    public bool IsSwapping => swapping;

      public void Restore(bool has, float savedCharge, int savedBatteries)
    {
        hasFlashlight = has;
        charge = savedCharge;
        batteries = savedBatteries;
        isOn = false;
        if (beam != null) beam.enabled = false;
        Changed?.Invoke();
    }



    // ---- internals ----

    void Toggle()
    {
        if (charge <= 0f) { Message?.Invoke("No charge. Press R to swap a battery"); return; }
        isOn = !isOn;
        Changed?.Invoke();
    }

    void StartSwap()
    {
        if (batteries <= 0) { Message?.Invoke("No spare batteries"); return; }
        if (charge >= notNeededAbove) { Message?.Invoke("Not needed yet"); return; }
        swapping = true;
        swapTimer = swapTime;
        Changed?.Invoke();
    }

    void FinishSwap()
    {
        swapping = false;
        batteries--;
        charge = Mathf.Min(100f, charge + batteryRestore);
        Changed?.Invoke();
    }

    void ApplyBeam()
    {
        bool lit = IsOn;
        beam.enabled = lit;
        if (!lit) return;

        if (charge < flickerBelow)
        {
            flickerTimer -= Time.deltaTime;
            if (flickerTimer <= 0f)
            {
                flickerFactor = UnityEngine.Random.value < 0.35f ? UnityEngine.Random.Range(0.1f, 0.5f) : 1f;
                flickerTimer = UnityEngine.Random.Range(0.05f, 0.25f);
            }
        }
        else flickerFactor = 1f;

        bool dim = charge < dimBelow;
        beam.intensity = baseIntensity * (dim ? 0.5f : 1f) * flickerFactor;
        beam.range = baseRange * (dim ? 0.7f : 1f);
    }
}
