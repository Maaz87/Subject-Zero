using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

/// <summary>
/// The keypad screen (a Canvas built in the Hierarchy). One per scene is enough.
/// A CodeLock opens it. The number buttons call PressDigit(0..9) from their OnClick lists,
/// and the Clear, Enter and Close buttons call Clear(), Submit() and Close().
/// The keyboard works too: number keys, Backspace, Enter, Esc.
/// A wrong code fires On Wrong (wire the shake animation and the buzz sound to it in the Inspector).
/// </summary>
public class CodePanel : MonoBehaviour
{
    public static CodePanel Instance { get; private set; }

    public GameObject panelRoot;          // the keypad window (switched off until a CodeLock opens it)
    public TextMeshProUGUI display;       // shows the digits typed so far
    public int maxDigits = 4;

    [Header("Inspector events (animations, sounds)")]
    public UnityEvent onWrong;
    public UnityEvent onCorrect;
    public UnityEvent onKeyPressed;

    public bool IsOpen { get; private set; }
    public int ClosedFrame { get; private set; } = -1;   // so the Esc that closes it doesn't also pause

    CodeLock currentLock;
    string typed = "";
    int openedFrame;
    PlayerLook look;
    PlayerMove move;
    Interactor interactor;

    void Awake()
    {
        Instance = this;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public void Open(CodeLock codeLock)
    {
        currentLock = codeLock;
        typed = "";
        RefreshDisplay();
        IsOpen = true;
        openedFrame = Time.frameCount;
        if (panelRoot != null) panelRoot.SetActive(true);
        SetPlayerLocked(true);
        if (EventSystem.current == null)
        {
            // the buttons need an EventSystem to be clicked
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        ClosedFrame = Time.frameCount;
        if (panelRoot != null) panelRoot.SetActive(false);
        SetPlayerLocked(false);
        currentLock = null;
    }

    public void PressDigit(int digit)
    {
        if (!IsOpen || typed.Length >= maxDigits) return;
        typed += digit.ToString();
        RefreshDisplay();
        onKeyPressed?.Invoke();
    }

    public void Clear()
    {
        typed = "";
        RefreshDisplay();
        onKeyPressed?.Invoke();
    }

    public void Submit()
    {
        if (!IsOpen || currentLock == null) return;
        if (typed == currentLock.code)
        {
            onCorrect?.Invoke();
            CodeLock unlocked = currentLock;
            Close();
            unlocked.Unlock();
        }
        else
        {
            onWrong?.Invoke();
            typed = "";
            RefreshDisplay();
        }
    }

    void RefreshDisplay()
    {
        if (display == null) return;
        string shown = typed;
        while (shown.Length < maxDigits) shown += "-";
        display.text = shown;
    }

    void Update()
    {
        if (!IsOpen || Keyboard.current == null) return;
        if (Time.frameCount <= openedFrame + 1) return;   // ignore the E press that opened it

        var kb = Keyboard.current;
        if (kb.escapeKey.wasPressedThisFrame) { Close(); return; }
        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { Submit(); return; }
        if (kb.backspaceKey.wasPressedThisFrame) { Clear(); return; }

        if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) PressDigit(0);
        if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) PressDigit(1);
        if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) PressDigit(2);
        if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) PressDigit(3);
        if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) PressDigit(4);
        if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) PressDigit(5);
        if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) PressDigit(6);
        if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) PressDigit(7);
        if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) PressDigit(8);
        if (kb.digit9Key.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame) PressDigit(9);
    }

    void SetPlayerLocked(bool locked)
    {
        if (move == null) move = FindFirstObjectByType<PlayerMove>();
        if (look == null) look = FindFirstObjectByType<PlayerLook>();
        if (interactor == null) interactor = FindFirstObjectByType<Interactor>();
        if (look != null) look.lookEnabled = !locked;
        if (move != null) move.moveEnabled = !locked;
        if (interactor != null) interactor.enabled = !locked;
        Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = locked;
    }
}
