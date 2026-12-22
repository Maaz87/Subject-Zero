using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The journal of fragments (documents and tapes) the player has found.
/// Tab opens the journal; A and D (or the arrow keys) change the page; Tab or Esc closes it.
/// </summary>
public class FragmentInventory : MonoBehaviour
{
    public static FragmentInventory Instance { get; private set; }

    [System.Serializable]
    public class Fragment
    {
        public string id;
        public string title;
        [TextArea] public string body;
    }

    public List<Fragment> fragments = new List<Fragment>();
    public event System.Action Changed;

    bool open;
    int index;
    float noticeTimer;
    string notice = "";
    PlayerLook look;
    PlayerMove move;
    Interactor interactor;
    GUIStyle titleStyle, bodyStyle, noticeStyle;

    void Awake()
    {
        Instance = this;
    }

    void RefreshPlayerRefs()
    {
        if (look == null) look = FindFirstObjectByType<PlayerLook>();
        if (move == null) move = FindFirstObjectByType<PlayerMove>();
        if (interactor == null) interactor = FindFirstObjectByType<Interactor>();
    }

    public void Add(string id, string title, string body)
    {
        if (fragments.Exists(f => f.id == id)) return;
        fragments.Add(new Fragment { id = id, title = title, body = body });
        notice = "Fragment added: " + title;
        noticeTimer = 3f;
        // Canvas HUD shows the notice when it exists (the OnGUI line below is only a fallback)
        if (HUDPanel.Instance != null) { HUDPanel.Instance.ShowNotice("Document added: " + title); noticeTimer = 0f; }
        Changed?.Invoke();
    }

    void Update()
    {
        noticeTimer -= Time.deltaTime;
        if (GameMenu.Instance != null) return;     // the journal handles Tab now
        var kb = Keyboard.current;
        if (kb == null) return;

        if (!open)
        {
            // The Canvas inventory is the documents screen: Tab opens it (on the Documents list).
            if (InventoryPanel.Instance != null)
            {
                if (kb.tabKey.wasPressedThisFrame && !InventoryPanel.Instance.IsOpen && InventoryPanel.Instance.ClosedFrame != Time.frameCount)
                {
                    RefreshPlayerRefs();
                    bool readerOpen = ReaderPanel.Instance != null && ReaderPanel.Instance.IsOpen;
                    if (look != null && look.lookEnabled && !readerOpen) InventoryPanel.Instance.Open();
                }
                return;
            }
            if (kb.tabKey.wasPressedThisFrame && fragments.Count > 0)
            {
                RefreshPlayerRefs();
                if (look != null && look.lookEnabled)
                    SetOpen(true);
            }
            return;
        }

        if (kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) { SetOpen(false); return; }
        if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) index = (index + 1) % fragments.Count;
        if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) index = (index - 1 + fragments.Count) % fragments.Count;
    }

    void SetOpen(bool value)
    {
        RefreshPlayerRefs();
        open = value;
        index = Mathf.Clamp(index, 0, Mathf.Max(0, fragments.Count - 1));
        if (look != null) look.lookEnabled = !open;
        if (move != null) move.moveEnabled = !open;
        if (interactor != null) interactor.enabled = !open;
    }

    void OnGUI()
    {
        if (noticeStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, wordWrap = true };
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
            noticeStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleLeft };
        }

        if (noticeTimer > 0f && !open)
            GUI.Label(new Rect(30f, Screen.height - 110f, 600f, 30f), notice, noticeStyle);

        if (!open || fragments.Count == 0) return;

        GUI.depth = -60;
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var f = fragments[index];
        float w = Mathf.Min(620f, Screen.width * 0.9f);
        float x = (Screen.width - w) * 0.5f;
        GUI.Label(new Rect(x, 60f, w, 60f), (index + 1) + " / " + fragments.Count + "   " + f.title, titleStyle);
        GUI.Label(new Rect(x, 130f, w, Screen.height - 220f), f.body, bodyStyle);
        GUI.Label(new Rect(x, Screen.height - 70f, w, 30f), "[A] [D] change    [Tab] close", noticeStyle);
    }
}
