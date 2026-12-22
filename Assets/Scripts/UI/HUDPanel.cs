using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The in-game HUD on a Canvas (inside the GameSystems prefab):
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
    public TextMeshProUGUI noticeText;         // "Checkpoint", top-right
    public GameObject holdPrompt;              // wake-up "Hold [E]" group (text + bar)
    public Image holdFill;                     // the bar, Image Type = Filled
    public float noticeSeconds = 2.5f;

    [Header("Colours")]
    public Color segmentOn = new Color(1f, 1f, 1f, 0.9f);
    public Color segmentLow = new Color(0.9f, 0.2f, 0.2f, 0.9f);
    public Color segmentOff = new Color(1f, 1f, 1f, 0.2f);

    Interactor interactor;
    FlashlightHUD flashHud;
    FlashlightController flashlight;
    float noticeTimer;

    /// <summary>Shows the wake-up "Hold [E]" prompt with the bar at progress (0..1). Negative hides it.</summary>
    public void SetHold(float progress)
    {
        if (holdPrompt != null) holdPrompt.SetActive(progress >= 0f);
        if (holdFill != null && progress >= 0f) holdFill.fillAmount = Mathf.Clamp01(progress);
    }

    /// <summary>The wake-up prompt with any label ("[A] [D]  Swing", "[Click]  Cut the strap") and its bar. Negative progress hides it.</summary>
    public void SetWake(string label, float progress)
    {
        SetHold(progress);
        if (holdPrompt == null || progress < 0f) return;
        var t = holdPrompt.GetComponentInChildren<TextMeshProUGUI>(true);
        if (t != null && t.text != label) t.text = label;
    }

    /// <summary>Shows a short notice top-right (for example "Checkpoint"). Can be called from a UnityEvent.</summary>
    public void ShowNotice(string text)
    {
        if (noticeText == null) return;
        noticeText.text = text;
        noticeText.alpha = 1f;
        noticeTimer = noticeSeconds;
    }

    void Awake()
    {
        Instance = this;
        // the texts hold sample words so the Canvas can be seen and edited in the Scene view; clear them for play
        if (noticeText != null) noticeText.text = "";
        if (promptText != null) promptText.text = "";
        if (messageText != null) messageText.text = "";
        if (holdPrompt != null) holdPrompt.SetActive(false);   // shown in the editor, hidden until the wake-up asks for it
    }

    void Update()
    {
        if (interactor == null) interactor = FindFirstObjectByType<Interactor>();
        if (flashHud == null) flashHud = FindFirstObjectByType<FlashlightHUD>();
        if (flashlight == null) flashlight = FindFirstObjectByType<FlashlightController>();

        // Crosshair and prompt: only while the player can interact (hidden in menus and readers)
        bool canInteract = interactor != null && interactor.isActiveAndEnabled;
        if (crosshair != null) crosshair.enabled = canInteract && (SubjectZeroSettings.Crosshair || interactor.Current != null);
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

        if (noticeText != null && noticeTimer > 0f)
        {
            noticeTimer -= Time.deltaTime;
            noticeText.alpha = Mathf.Clamp01(noticeTimer);   // fades in the last second
            if (noticeTimer <= 0f) noticeText.text = "";
        }

        if (messageText != null) messageText.text = flashHud != null ? flashHud.CurrentMessage : "";
    }
}
