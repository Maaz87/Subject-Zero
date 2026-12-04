using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

/// <summary>
/// TMP Canvas UI panel for reading documents.
/// Place on a Canvas inside GameSystems.prefab.
/// Locks player movement, look, and interactor while open.
/// </summary>
public class ReaderPanel : MonoBehaviour
{
    public static ReaderPanel Instance { get; private set; }

    [Header("UI References")]
    public GameObject panelRoot;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI bodyText;
    public TextMeshProUGUI promptText;

    bool isOpen;
    int openedFrame;
    PlayerLook look;
    PlayerMove move;
    Interactor interactor;
    System.Action onCloseCallback;
    UnityEvent currentOnFirstRead;
    string docId;
    string docTitle;
    string docBody;

    void Awake()
    {
        Instance = this;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    void Start()
    {
        look = FindFirstObjectByType<PlayerLook>();
        move = FindFirstObjectByType<PlayerMove>();
        interactor = FindFirstObjectByType<Interactor>();
    }

    public void Show(DocumentData data, System.Action onClose = null)
    {
        if (data == null) return;
        Show(data.id, data.title, data.body, data.onFirstRead, onClose);
    }

    public void Show(string id, string title, string body, UnityEvent onFirstRead, System.Action onClose = null)
    {
        isOpen = true;
        openedFrame = Time.frameCount;
        onCloseCallback = onClose;

        docId = id;
        docTitle = title;
        docBody = body;
        currentOnFirstRead = onFirstRead;

        if (panelRoot != null) panelRoot.SetActive(true);
        if (titleText != null) titleText.text = title;
        if (bodyText != null) bodyText.text = body;
        if (promptText != null) promptText.text = "[E] Close";

        if (look != null) look.lookEnabled = false;
        if (move != null) move.moveEnabled = false;
        if (interactor != null) interactor.enabled = false;

        // Add to FragmentInventory on read
        if (!string.IsNullOrEmpty(docId) && FragmentInventory.Instance != null)
        {
            FragmentInventory.Instance.Add(docId, docTitle, docBody);
        }

        if (currentOnFirstRead != null)
        {
            currentOnFirstRead.Invoke();
            currentOnFirstRead = null;
        }
    }

    void Update()
    {
        if (!isOpen) return;
        if (Time.frameCount <= openedFrame + 1) return; // ignore same frame press

        bool close = (Keyboard.current != null) &&
                     (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame);
        if (close)
        {
            Close();
        }
    }

    public void Close()
    {
        isOpen = false;
        if (panelRoot != null) panelRoot.SetActive(false);

        if (look != null) look.lookEnabled = true;
        if (move != null) move.moveEnabled = true;
        if (interactor != null) interactor.enabled = true;

        onCloseCallback?.Invoke();
        onCloseCallback = null;
    }
}
