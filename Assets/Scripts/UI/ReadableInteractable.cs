using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// A document the player reads (the consent form, the chart, the register, the rules board).
/// Press E to open a paper panel with the text; look and movement lock; E or Esc closes it.
/// Paste the exact locked story text into Body. Shown on the Canvas ReaderPanel; OnGUI is only a fallback.
/// </summary>
public class ReadableInteractable : MonoBehaviour, IInteractable, IPromptOptions
{
    public string prompt = "Read";
    public string title = "";
    [TextArea(4, 14)] public string body = "";
    public UnityEvent onFirstRead;       // for example set a story flag when the form is read
    [Tooltip("Tick when On First Read must fire only once in the whole game (for example a corruption raise), not once per visit.")]
    public bool firstReadOncePerGame;

    static ReadableInteractable openOne;

    bool hasRead;
    int openedFrame;
    PlayerLook look;
    PlayerMove move;
    Interactor interactor;
    GUIStyle titleStyle, bodyStyle, footStyle;

    string OnceId => gameObject.scene.name + "/" + name + "/read";

    void Start()
    {
        if (firstReadOncePerGame && GameState.Instance != null && GameState.Instance.IsCollected(OnceId)) hasRead = true;
    }

    void MarkRead()
    {
        hasRead = true;
        if (firstReadOncePerGame && GameState.Instance != null) GameState.Instance.MarkCollected(OnceId);
    }

    public string Prompt => prompt;
    public string ActionType => "read";
    public bool AlwaysShowWord => false;

    public void Interact(Interactor who)
    {
        if (openOne != null) return;

        // Use the Canvas + TextMeshPro reader panel (in the GameSystems prefab) when it exists.
        // The empty id means FragmentInventory is not touched here (DocumentFragment still does that).
        if (ReaderPanel.Instance != null)
        {
            if (ReaderPanel.Instance.IsOpen) return;
            ReaderPanel.Instance.Show("", title, body, null);
            // Put it in the inventory's Documents list (Add ignores duplicates).
            var fragment = GetComponent<DocumentFragment>();
            if (fragment != null) fragment.Collect();
            if (!hasRead)
            {
                MarkRead();
                onFirstRead?.Invoke();
            }
            return;
        }

        // Fallback: old OnGUI panel, only used if the GameSystems prefab is missing.
        openOne = this;
        openedFrame = Time.frameCount;

        look = FindFirstObjectByType<PlayerLook>();
        move = FindFirstObjectByType<PlayerMove>();
        interactor = who;

        if (look != null) look.lookEnabled = false;
        if (move != null) move.moveEnabled = false;
        if (interactor != null) interactor.enabled = false;   // also hides the prompt

        if (!hasRead)
        {
            MarkRead();
            onFirstRead?.Invoke();
        }
    }

    void Update()
    {
        if (openOne != this) return;
        if (Time.frameCount <= openedFrame + 1) return;       // ignore the press that opened it

        bool close = (Keyboard.current != null) &&
                     (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame);
        if (close) Close();
    }

    void Close()
    {
        openOne = null;
        if (look != null) look.lookEnabled = true;
        if (move != null) move.moveEnabled = true;
        if (interactor != null) interactor.enabled = true;
    }

    void OnGUI()
    {
        if (openOne != this) return;

        if (bodyStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, wordWrap = true };
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
            footStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = bodyStyle.normal.textColor = new Color(0.1f, 0.09f, 0.07f);
            footStyle.normal.textColor = new Color(0.3f, 0.28f, 0.22f);
        }

        GUI.depth = -50;
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

        float w = Mathf.Min(560f, Screen.width * 0.9f);
        float h = Mathf.Min(680f, Screen.height * 0.9f);
        Rect page = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

        GUI.color = new Color(0.85f, 0.82f, 0.72f, 1f);
        GUI.DrawTexture(page, Texture2D.whiteTexture);
        GUI.color = Color.white;

        float pad = 28f;
        float y = page.y + pad;
        if (!string.IsNullOrEmpty(title))
        {
            GUI.Label(new Rect(page.x + pad, y, w - pad * 2f, 70f), title, titleStyle);
            y += 70f;
        }
        GUI.Label(new Rect(page.x + pad, y, w - pad * 2f, page.yMax - y - 50f), body, bodyStyle);
        GUI.Label(new Rect(page.x, page.yMax - 40f, w, 30f), "[E]", footStyle);
    }
}
