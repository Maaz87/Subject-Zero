using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

/// <summary>
/// The inventory screen (Canvas + TextMeshPro,
/// inside the GameSystems prefab). It does not change any pickup script: it reads what the player
/// has from FlashlightController, GameState and FragmentInventory.
///   I            open / close
///   W / S        choose a document
///   E or Enter   read the chosen document (opens the ReaderPanel)
/// It also shows a short "Picked up: ..." message bottom-left whenever something new is collected.
/// </summary>
public class InventoryPanel : MonoBehaviour
{
    [Header("UI References (filled by the builder)")]
    public GameObject root;                    // the dark full-screen panel, hidden when closed
    public TextMeshProUGUI[] slotNames;        // one per item slot
    public TextMeshProUGUI[] slotDetails;      // small line under each slot name
    public TextMeshProUGUI documentsText;      // list of documents found
    public TextMeshProUGUI toastText;          // "Picked up: ..." message

    public static InventoryPanel Instance { get; private set; }
    public bool IsOpen => isOpen;

    bool isOpen;
    int openedFrame;
    public int ClosedFrame { get; private set; } = -1;
    int selectedDoc;
    float toastTimer;

    PlayerLook look;
    PlayerMove move;
    Interactor interactor;
    FlashlightController flashlight;

    // what the player had last frame, to notice new pickups
    bool hadFlashlight, hadKey, hadFuse;
    int lastBatteries, lastDocs;

    struct Item { public string name; public string detail; }

    void Awake()
    {
        Instance = this;
        if (root != null) root.SetActive(false);
        if (toastText != null) toastText.text = "";
    }

    void RefreshRefs()
    {
        if (look == null) look = FindFirstObjectByType<PlayerLook>();
        if (move == null) move = FindFirstObjectByType<PlayerMove>();
        if (interactor == null) interactor = FindFirstObjectByType<Interactor>();
        if (flashlight == null) flashlight = FindFirstObjectByType<FlashlightController>();
    }

    void Update()
    {
        // the journal (GameMenu) replaces this screen and its toasts
        if (GameMenu.Instance != null) { if (isOpen) Close(); if (root != null && root.activeSelf) root.SetActive(false); if (toastText != null) toastText.text = ""; return; }
        RefreshRefs();
        CheckForNewItems();

        if (toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            if (toastText != null)
                toastText.alpha = Mathf.Clamp01(toastTimer);   // fades out in the last second
        }

        var kb = Keyboard.current;
        if (kb == null) return;

        if (!isOpen)
        {
            bool readerOpen = ReaderPanel.Instance != null && ReaderPanel.Instance.IsOpen;
            bool playerFree = look != null && look.lookEnabled;
            if (kb.iKey.wasPressedThisFrame && playerFree && !readerOpen) Open();
            return;
        }

        if (Time.frameCount <= openedFrame + 1) return;   // ignore the press that opened it

        if (kb.iKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) { Close(); return; }   // Esc is left to the pause menu

        int docCount = Docs().Count;
        if (docCount > 0)
        {
            if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) { selectedDoc = (selectedDoc + 1) % docCount; Refresh(); }
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) { selectedDoc = (selectedDoc - 1 + docCount) % docCount; Refresh(); }
            if (kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) ReadSelected();
        }
    }

    public void Open()
    {
        if (GameMenu.Instance != null) { GameMenu.Instance.Open(GameMenu.Tab.Inventory); return; }
        isOpen = true;
        openedFrame = Time.frameCount;
        if (root != null) root.SetActive(true);
        SetPlayerLocked(true);
        EnsureEventSystem();
        Cursor.lockState = CursorLockMode.None;   // so the Close button can be clicked
        Cursor.visible = true;
        Refresh();
    }

    // Also called by the Close button's OnClick().
    public void Close()
    {
        isOpen = false;
        ClosedFrame = Time.frameCount;
        if (root != null) root.SetActive(false);
        SetPlayerLocked(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void ReadSelected()
    {
        var docs = Docs();
        if (selectedDoc < 0 || selectedDoc >= docs.Count) return;
        var f = docs[selectedDoc];
        Close();
        // Empty id: the document is already in the list, so it is not added again.
        if (ReaderPanel.Instance != null) ReaderPanel.Instance.Show("", f.title, f.body, null);
    }

    void SetPlayerLocked(bool locked)
    {
        RefreshRefs();
        if (look != null) look.lookEnabled = !locked;
        if (move != null) move.moveEnabled = !locked;
        if (interactor != null) interactor.enabled = !locked;
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    List<FragmentInventory.Fragment> Docs()
    {
        if (FragmentInventory.Instance == null) return new List<FragmentInventory.Fragment>();
        return FragmentInventory.Instance.fragments;
    }

    List<Item> Items()
    {
        var items = new List<Item>();
        if (flashlight != null && flashlight.HasFlashlight)
            items.Add(new Item { name = "Flashlight", detail = "Charge " + Mathf.RoundToInt(flashlight.Charge) + "%" });
        if (flashlight != null && flashlight.Batteries > 0)
            items.Add(new Item { name = "Battery  x" + flashlight.Batteries, detail = "[R] to swap" });
        if (GameState.Instance != null && GameState.Instance.HasRecKey)
            items.Add(new Item { name = "REC. Key", detail = "Opens Records" });
        if (GameState.Instance != null && GameState.Instance.HasFuse && !GameState.Instance.PowerRestored)
            items.Add(new Item { name = "Fuse", detail = "For the fuse box" });
        return items;
    }

    void Refresh()
    {
        var items = Items();
        for (int i = 0; i < slotNames.Length; i++)
        {
            bool has = i < items.Count;
            if (slotNames[i] != null) slotNames[i].text = has ? items[i].name : "";
            if (i < slotDetails.Length && slotDetails[i] != null) slotDetails[i].text = has ? items[i].detail : "";
        }

        if (documentsText == null) return;
        var docs = Docs();
        if (docs.Count == 0) { documentsText.text = "<i>No documents yet.</i>"; return; }
        selectedDoc = Mathf.Clamp(selectedDoc, 0, docs.Count - 1);
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < docs.Count; i++)
        {
            if (i == selectedDoc) sb.Append("<color=#E8D8A8>> ").Append(docs[i].title).Append("</color>\n");
            else sb.Append("   ").Append(docs[i].title).Append("\n");
        }
        documentsText.text = sb.ToString();
    }

    void CheckForNewItems()
    {
        bool hasFlash = flashlight != null && flashlight.HasFlashlight;
        int batteries = flashlight != null ? flashlight.Batteries : 0;
        bool hasKey = GameState.Instance != null && GameState.Instance.HasRecKey;
        bool hasFuse = GameState.Instance != null && GameState.Instance.HasFuse;
        int docs = Docs().Count;

        if (hasFlash && !hadFlashlight) Toast("Picked up: Flashlight");
        if (batteries > lastBatteries) Toast("Picked up: Battery");
        if (hasKey && !hadKey) Toast("Picked up: REC. Key");
        if (hasFuse && !hadFuse) Toast("Picked up: Fuse");
        if (docs > lastDocs) Toast("Document added. Press [I] to view");

        hadFlashlight = hasFlash; lastBatteries = batteries; hadKey = hasKey; hadFuse = hasFuse; lastDocs = docs;
        if (isOpen) Refresh();
    }

    void Toast(string message)
    {
        if (toastText == null) return;
        toastText.text = message;
        toastText.alpha = 1f;
        toastTimer = 3f;
    }
}
