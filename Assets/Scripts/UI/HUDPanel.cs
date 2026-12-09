using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The in-game HUD on a Canvas (built by Tools > Hollowmere > Build HUD inside the GameSystems prefab):
/// the crosshair dot, the "[E] Take key" prompt, the 4-segment battery bar with the spare count,
/// and short flashlight hints ("Not needed yet"). It only reads values from Interactor and FlashlightHUD
/// and turns the Canvas objects on and off; how everything looks is set in the Inspector.
/// </summary>
public class HUDPanel : MonoBehaviour
{
    public static HUDPanel Instance { get; private set; }

    [Header("UI References (filled by the builder)")]
    public Image crosshair;
    public TextMeshProUGUI promptText;
    public GameObject batteryGroup;
    public Image[] batterySegments;            // 4 segments, left to right
    public TextMeshProUGUI batteryCountText;
    public TextMeshProUGUI messageText;

    [Header("Colours")]
    public Color segmentOn = new Color(1f, 1f, 1f, 0.9f);
    public Color segmentLow = new Color(0.9f, 0.2f, 0.2f, 0.9f);
    public Color segmentOff = new Color(1f, 1f, 1f, 0.2f);

    Interactor interactor;
    FlashlightHUD flashHud;
    FlashlightController flashlight;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        if (interactor == null) interactor = FindFirstObjectByType<Interactor>();
        if (flashHud == null) flashHud = FindFirstObjectByType<FlashlightHUD>();
        if (flashlight == null) flashlight = FindFirstObjectByType<FlashlightController>();

        // Crosshair and prompt: only while the player can interact (hidden in menus and readers)
        bool canInteract = interactor != null && interactor.isActiveAndEnabled;
        if (crosshair != null) crosshair.enabled = canInteract;
        if (promptText != null) promptText.text = canInteract ? interactor.PromptText : "";

        // Battery bar
        bool showBar = flashHud != null && flashHud.BarVisible && flashlight != null;
        if (batteryGroup != null && batteryGroup.activeSelf != showBar) batteryGroup.SetActive(showBar);
        if (showBar)
        {
            int filled = Mathf.CeilToInt(flashlight.Charge / 25f);
            bool low = flashlight.Charge < 25f;
            for (int i = 0; i < batterySegments.Length; i++)
                if (batterySegments[i] != null)
                    batterySegments[i].color = i < filled ? (low ? segmentLow : segmentOn) : segmentOff;
            if (batteryCountText != null) batteryCountText.text = "x" + flashlight.Batteries;
        }

        if (messageText != null) messageText.text = flashHud != null ? flashHud.CurrentMessage : "";
    }
}
