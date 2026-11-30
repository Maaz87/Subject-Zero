using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Looks straight ahead from the camera. If the first thing hit is an IInteractable, shows a prompt and
/// calls Interact when E is pressed. Walls block the ray, so you cannot interact through them.
/// Prompt style: key only ("[E]"), except the word is shown for the first few uses of each kind of
/// action (teachCount) and always for states that need it (IPromptOptions.AlwaysShowWord).
/// The prompt and crosshair use OnGUI for now: swap them for a Canvas later.
/// </summary>
[RequireComponent(typeof(PlayerInputs))]
public class Interactor : MonoBehaviour
{
    public Camera cam;                    // the Main Camera
    public float reach = 2f;
    public LayerMask hitMask = ~0;        // set to "everything except Player"

    [Tooltip("How many times each kind of action shows its word before it becomes just the key")]
    public int teachCount = 2;

    PlayerInputs input;
    IInteractable current;
    IPromptOptions options;
    GUIStyle style;
    readonly Dictionary<string, int> uses = new Dictionary<string, int>();

    public IInteractable Current => current;

    void Awake()
    {
        input = GetComponent<PlayerInputs>();
    }

    void Update()
    {
        current = null;
        options = null;

        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit,
                            reach, hitMask, QueryTriggerInteraction.Ignore))
        {
            current = hit.collider.GetComponentInParent<IInteractable>();
            options = hit.collider.GetComponentInParent<IPromptOptions>();
        }

        if (current != null && input.InteractPressed)
        {
            string key = ActionKey();
            current.Interact(this);
            uses.TryGetValue(key, out int n);
            uses[key] = n + 1;
        }
    }

    string ActionKey()
    {
        return options != null ? options.ActionType : current.Prompt;
    }

    bool ShowWord()
    {
        if (options != null && options.AlwaysShowWord) return true;
        uses.TryGetValue(ActionKey(), out int n);
        return n < teachCount;
    }

    /// <summary>Call this on a new game to teach the prompts again.</summary>
    public void ResetTeaching() { uses.Clear(); }

    void OnGUI()
    {
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;

        GUI.color = new Color(1f, 1f, 1f, 0.6f);
        GUI.DrawTexture(new Rect(cx - 2f, cy - 2f, 4f, 4f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (current == null || string.IsNullOrEmpty(current.Prompt)) return;

        if (style == null)
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };

        string text = ShowWord() ? "[E]  " + current.Prompt : "[E]";
        GUI.Label(new Rect(cx - 250f, cy + 40f, 500f, 40f), text, style);
    }
}
