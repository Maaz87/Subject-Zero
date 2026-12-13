using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The journal screen: Inventory, Files, Objectives, Map and Collection tabs.
/// I, Tab, J and M open it on their tab; Q / E change tab; the same key or Esc closes it. The game pauses while it is open.
/// </summary>
public class GameMenu : MonoBehaviour
{
    public enum Tab { Inventory, Files, Objectives, Map, Collection }
    static readonly string[] TabNames = { "INVENTORY", "FILES", "OBJECTIVES", "MAP", "COLLECTION" };

    public static GameMenu Instance { get; private set; }
    public bool IsOpen { get; private set; }
    public int ClosedFrame { get; private set; } = -1;
    public Tab Current { get; private set; }

    Canvas canvas;
    RectTransform root, content;
    SZButton[] tabButtons;
    TextMeshProUGUI footer;
    int openedFrame;
    int selInv, selDoc, docScroll;
    float prevTimeScale = 1f;

    void Awake()
    {
        Instance = this;
        canvas = SZUI.MakeCanvas("SZ Journal", 900, transform);
        root = (RectTransform)canvas.transform;
        canvas.gameObject.AddComponent<CanvasGroup>();
        Build();
        canvas.gameObject.SetActive(false);
    }

    void Build()
    {
        SZUI.FillImg(root, "Dim", new Color(0.005f, 0.012f, 0.015f, 0.94f)).raycastTarget = true;
        var bgs = SZUI.MenuBackground();
        if (bgs != null) { var bg = SZUI.FillImg(root, "Art", new Color(1, 1, 1, 0.14f)); bg.sprite = bgs; bg.preserveAspect = false; }
        var card = SZUI.Card(root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1720, 940));
        card.pivot = new Vector2(0.5f, 0.5f); card.anchoredPosition = new Vector2(0, -10);
        SZUI.Text(card, "Patient", "PATIENT NO. 14", 22, SZUI.Grey, new Vector2(0, 1), new Vector2(56, -30), new Vector2(400, 30), TextAlignmentOptions.TopLeft, FontStyles.Italic);
        tabButtons = new SZButton[TabNames.Length];
        for (int i = 0; i < TabNames.Length; i++)
        {
            int idx = i;
            tabButtons[i] = SZUI.Button(card, TabNames[i], () => Show((Tab)idx), new Vector2(0, 1), new Vector2(56 + i * 272, -70), new Vector2(256, 56), 24);
            tabButtons[i].GetComponent<RectTransform>().pivot = new Vector2(0, 1);
            tabButtons[i].GetComponent<RectTransform>().anchoredPosition = new Vector2(56 + i * 272, -70);
        }
        SZUI.Line(card, new Vector2(0.5f, 1), new Vector2(0, -144), 1608, SZUI.TealDim);
        content = SZUI.Rect(card, "Content", new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(1608, 700), new Vector2(0.5f, 1));
        footer = SZUI.Text(card, "Footer", "", 19, SZUI.Grey, new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(1608, 28), TextAlignmentOptions.Center, FontStyles.Normal, new Vector2(0.5f, 0));
    }

    // ------------------------------------------------------------------ open / close

    public void Open(Tab tab)
    {
        if (!IsOpen)
        {
            IsOpen = true;
            openedFrame = Time.frameCount;
            prevTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            canvas.gameObject.SetActive(true);
            SZAnim.Play(canvas.gameObject, "SZFadeIn", "Open");
            LockPlayer(true);
            SZUI.EnsureEventSystem();
        }
        Show(tab);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        ClosedFrame = Time.frameCount;
        canvas.gameObject.SetActive(false);
        Time.timeScale = prevTimeScale;
        LockPlayer(false);
    }

    static void LockPlayer(bool locked)
    {
        var look = FindFirstObjectByType<PlayerLook>();
        var move = FindFirstObjectByType<PlayerMove>();
        var inter = FindFirstObjectByType<Interactor>();
        if (look != null) look.lookEnabled = !locked;
        if (move != null) move.moveEnabled = !locked;
        if (inter != null) inter.enabled = !locked;
        Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = locked;
    }

    public void Show(Tab tab)
    {
        Current = tab;
        for (int i = 0; i < tabButtons.Length; i++) tabButtons[i].SetToggled(i == (int)tab);
        SZUI.ClearChildren(content);
        // destroy is deferred to the end of the frame: build into a fresh holder
        var holder = SZUI.Rect(content, "Page", new Vector2(0.5f, 1), Vector2.zero, content.sizeDelta, new Vector2(0.5f, 1));
        switch (tab)
        {
            case Tab.Inventory: BuildInventory(holder); break;
            case Tab.Files: BuildFiles(holder); break;
            case Tab.Objectives: BuildObjectives(holder); break;
            case Tab.Map: BuildMap(holder); break;
            case Tab.Collection: BuildCollection(holder); break;
        }
        footer.text = "<color=#87D9D4>[Q] [E]</color> change tab     <color=#87D9D4>[W] [A] [S] [D]</color> choose     " +
                      (tab == Tab.Files ? "<color=#87D9D4>[Enter]</color> read     " : tab == Tab.Inventory ? "<color=#87D9D4>[Enter]</color> put in hand     " : "") +
                      "<color=#87D9D4>[Esc]</color> close";
    }

    // ------------------------------------------------------------------ input

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (!IsOpen)
        {
            if (!CanOpen()) return;
            if (kb.iKey.wasPressedThisFrame) Open(Tab.Inventory);
            else if (kb.tabKey.wasPressedThisFrame) Open(Tab.Files);
            else if (kb.jKey.wasPressedThisFrame) Open(Tab.Objectives);
            else if (kb.mKey.wasPressedThisFrame) Open(Tab.Map);
            return;
        }
        if (Time.frameCount <= openedFrame) return;

        if (kb.escapeKey.wasPressedThisFrame || (kb.iKey.wasPressedThisFrame && Current == Tab.Inventory) || (kb.tabKey.wasPressedThisFrame && Current == Tab.Files)
            || (kb.jKey.wasPressedThisFrame && Current == Tab.Objectives) || (kb.mKey.wasPressedThisFrame && Current == Tab.Map)) { Close(); return; }
        if (kb.iKey.wasPressedThisFrame) { Show(Tab.Inventory); return; }
        if (kb.tabKey.wasPressedThisFrame) { Show(Tab.Files); return; }
        if (kb.jKey.wasPressedThisFrame) { Show(Tab.Objectives); return; }
        if (kb.mKey.wasPressedThisFrame) { Show(Tab.Map); return; }
        if (kb.qKey.wasPressedThisFrame) { Show((Tab)(((int)Current + TabNames.Length - 1) % TabNames.Length)); return; }
        if (kb.eKey.wasPressedThisFrame) { Show((Tab)(((int)Current + 1) % TabNames.Length)); return; }

        bool up = kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame, down = kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
        bool left = kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame, right = kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;
        bool ok = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
        if (Current == Tab.Inventory)
        {
            int n = Items.Carried(WorldState.Capture()).Count;
            if (n > 0)
            {
                int before = selInv;
                if (right) selInv = Mathf.Min(n - 1, selInv + 1);
                if (left) selInv = Mathf.Max(0, selInv - 1);
                if (down) selInv = Mathf.Min(n - 1, selInv + 4);
                if (up) selInv = Mathf.Max(0, selInv - 4);
                if (ok) { HeldItem.Pick(WorldState.Capture(), selInv); Show(Tab.Inventory); }
                else if (before != selInv) Show(Tab.Inventory);
            }
        }
        else if (Current == Tab.Files)
        {
            var docs = Docs();
            if (docs.Count > 0)
            {
                int before = selDoc;
                if (down) selDoc = Mathf.Min(docs.Count - 1, selDoc + 1);
                if (up) selDoc = Mathf.Max(0, selDoc - 1);
                if (ok) { ReadSelected(); return; }
                if (before != selDoc) Show(Tab.Files);
            }
        }
    }

    bool CanOpen()
    {
        if (!GameSession.InGameplay || Time.timeScale == 0f || PlayerState.UIOpen || PlayerState.IsHidden) return false;
        if (ClosedFrame == Time.frameCount) return false;
        var look = FindFirstObjectByType<PlayerLook>();
        return look != null && look.lookEnabled;
    }

    // ------------------------------------------------------------------ tabs

    void BuildInventory(RectTransform p)
    {
        var w = WorldState.Capture();
        var carried = Items.Carried(w);
        selInv = Mathf.Clamp(selInv, 0, Mathf.Max(0, carried.Count - 1));
        const int Cols = 4; const float S = 196f, G = 16f;
        for (int i = 0; i < 12; i++)
        {
            int cx = i % Cols, cy = i / Cols;
            var slot = SZUI.Rect(p, "Slot" + i, new Vector2(0, 1), new Vector2(20 + cx * (S + G), -10 - cy * (S + G)), new Vector2(S, S), new Vector2(0, 1));
            bool has = i < carried.Count, sel = has && i == selInv;
            SZUI.FillImg(slot, "Back", sel ? new Color(SZUI.Teal.r, SZUI.Teal.g, SZUI.Teal.b, 0.22f) : new Color(0, 0, 0, 0.3f));
            var fr = SZUI.FillImg(slot, "Frame", sel ? SZUI.Accent : SZUI.TealDim); fr.sprite = SZUI.Outline(); fr.type = Image.Type.Sliced;
            if (!has) continue;
            var def = carried[i].Key;
            var ic = SZUI.Img(slot, "Icon", Color.white, new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(140, 130), Items.Icon(def.icon), new Vector2(0.5f, 1));
            ic.preserveAspect = true;
            SZUI.Text(slot, "Name", def.name, 19, sel ? SZUI.Accent : SZUI.Cream, new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(S - 12, 46), TextAlignmentOptions.Bottom, FontStyles.Italic, new Vector2(0.5f, 0));
            if (carried[i].Value > 1) SZUI.Text(slot, "Count", "x" + carried[i].Value, 22, SZUI.Accent, new Vector2(1, 1), new Vector2(-10, -8), new Vector2(70, 30), TextAlignmentOptions.TopRight, FontStyles.Bold, new Vector2(1, 1));
            if (def.id == HeldItem.Selected) SZUI.Text(slot, "Hand", "IN HAND", 14, SZUI.Accent, new Vector2(0, 1), new Vector2(10, -8), new Vector2(120, 20), TextAlignmentOptions.TopLeft, FontStyles.Bold, new Vector2(0, 1));
            int idx = i;
            var b = slot.gameObject.AddComponent<Image>(); b.color = new Color(0, 0, 0, 0); b.raycastTarget = true;
            var btn = slot.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { if (selInv == idx) HeldItem.Pick(WorldState.Capture(), idx); selInv = idx; Show(Tab.Inventory); });
        }

        var detail = SZUI.Card(p, "Detail", new Vector2(1, 1), new Vector2(-10, -10), new Vector2(720, 680), new Color(0.02f, 0.05f, 0.06f, 0.55f));
        detail.pivot = new Vector2(1, 1); detail.anchoredPosition = new Vector2(-10, -10);
        if (carried.Count == 0)
        {
            SZUI.Text(detail, "Empty", "Your pockets are empty.", 30, SZUI.Grey, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 60), TextAlignmentOptions.Center, FontStyles.Italic, new Vector2(0.5f, 0.5f));
            return;
        }
        var d = carried[selInv].Key;
        var big = SZUI.Img(detail, "Icon", Color.white, new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(380, 300), Items.Icon(d.icon), new Vector2(0.5f, 1));
        big.preserveAspect = true;
        SZUI.Title(detail, d.name.ToUpper(), new Vector2(0, 1), new Vector2(50, -350), 46).rectTransform.pivot = new Vector2(0, 1);
        SZUI.Text(detail, "Desc", d.description, 26, SZUI.Cream, new Vector2(0, 1), new Vector2(50, -420), new Vector2(620, 120), TextAlignmentOptions.TopLeft, FontStyles.Italic, new Vector2(0, 1));
        SZUI.Text(detail, "Use", d.useHint, 22, SZUI.Teal, new Vector2(0, 1), new Vector2(50, -545), new Vector2(620, 40), TextAlignmentOptions.TopLeft, FontStyles.Normal, new Vector2(0, 1));
        bool inHand = d.id == HeldItem.Selected;
        var hb = SZUI.Button(detail, inHand ? "IN HAND" : "PUT IN HAND", () => { HeldItem.Pick(WorldState.Capture(), selInv); Show(Tab.Inventory); },
                             new Vector2(0, 0), new Vector2(50, 40), new Vector2(300, 56), 24);
        hb.GetComponent<RectTransform>().pivot = new Vector2(0, 0); hb.GetComponent<RectTransform>().anchoredPosition = new Vector2(50, 40);
        hb.SetToggled(inHand);
    }

    static List<FragmentInventory.Fragment> Docs() => FragmentInventory.Instance != null ? FragmentInventory.Instance.fragments : new List<FragmentInventory.Fragment>();

    void BuildFiles(RectTransform p)
    {
        var docs = Docs();
        if (docs.Count == 0)
        {
            SZUI.Text(p, "Empty", "No documents yet. Papers and tapes you find are kept here.", 30, SZUI.Grey, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 60), TextAlignmentOptions.Center, FontStyles.Italic, new Vector2(0.5f, 0.5f));
            return;
        }
        selDoc = Mathf.Clamp(selDoc, 0, docs.Count - 1);
        const int Rows = 13; const float RowH = 50f;
        if (selDoc < docScroll) docScroll = selDoc;
        if (selDoc >= docScroll + Rows) docScroll = selDoc - Rows + 1;
        SZUI.Text(p, "Count", docs.Count + (docs.Count == 1 ? " document" : " documents"), 20, SZUI.Grey, new Vector2(0, 1), new Vector2(20, 0), new Vector2(560, 28), TextAlignmentOptions.TopLeft, FontStyles.Italic, new Vector2(0, 1));
        for (int r = 0; r < Rows && docScroll + r < docs.Count; r++)
        {
            int i = docScroll + r;
            bool sel = i == selDoc;
            var row = SZUI.Rect(p, "Doc" + i, new Vector2(0, 1), new Vector2(20, -36 - r * RowH), new Vector2(600, RowH - 6), new Vector2(0, 1));
            var bgi = row.gameObject.AddComponent<Image>(); bgi.color = sel ? SZUI.Teal : new Color(0, 0, 0, 0.25f);
            SZUI.Text(row, "T", docs[i].title, 22, sel ? SZUI.DarkText : SZUI.Teal, new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(570, RowH - 8), TextAlignmentOptions.Left, sel ? FontStyles.Bold | FontStyles.Italic : FontStyles.Italic, new Vector2(0, 0.5f)).textWrappingMode = TextWrappingModes.NoWrap;
            int idx = i;
            var btn = row.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { if (selDoc == idx) ReadSelected(); else { selDoc = idx; Show(Tab.Files); } });
        }
        if (docs.Count > Rows) SZUI.Text(p, "More", (docScroll + 1) + "-" + Mathf.Min(docs.Count, docScroll + Rows) + " of " + docs.Count, 18, SZUI.Grey, new Vector2(0, 1), new Vector2(20, -36 - Rows * RowH), new Vector2(600, 26), TextAlignmentOptions.TopRight, FontStyles.Italic, new Vector2(0, 1));

        var paper = SZUI.Card(p, "Preview", new Vector2(1, 1), new Vector2(-10, 0), new Vector2(920, 690), new Color(0.02f, 0.05f, 0.06f, 0.55f));
        paper.pivot = new Vector2(1, 1); paper.anchoredPosition = new Vector2(-10, 0);
        var d = docs[selDoc];
        SZUI.Text(paper, "Title", d.title, 34, SZUI.Accent, new Vector2(0, 1), new Vector2(40, -30), new Vector2(840, 50), TextAlignmentOptions.TopLeft, FontStyles.Bold | FontStyles.Italic, new Vector2(0, 1));
        var body = SZUI.Text(paper, "Body", d.body, 22, SZUI.Cream, new Vector2(0, 1), new Vector2(40, -96), new Vector2(840, 520), TextAlignmentOptions.TopLeft, FontStyles.Normal, new Vector2(0, 1));
        body.overflowMode = TextOverflowModes.Ellipsis;
        var rb = SZUI.Button(paper, "READ", ReadSelected, new Vector2(1, 0), new Vector2(-40, 30), new Vector2(200, 52), 24);
        rb.GetComponent<RectTransform>().pivot = new Vector2(1, 0); rb.GetComponent<RectTransform>().anchoredPosition = new Vector2(-40, 30);
    }

    void ReadSelected()
    {
        var docs = Docs();
        if (selDoc < 0 || selDoc >= docs.Count) return;
        var f = docs[selDoc];
        Close();
        if (ReaderPanel.Instance != null) ReaderPanel.Instance.Show("", f.title, f.body, null);
    }

    void BuildObjectives(RectTransform p)
    {
        var w = WorldState.Capture();
        int cur = Objectives.CurrentIndex(w);
        var curObj = Objectives.All[cur];
        // left: the current objective, large, with its hint
        var focus = SZUI.Card(p, "Current", new Vector2(0, 1), new Vector2(10, 0), new Vector2(760, 690), new Color(0.02f, 0.05f, 0.06f, 0.55f));
        focus.pivot = new Vector2(0, 1); focus.anchoredPosition = new Vector2(10, 0);
        SZUI.Text(focus, "Chapter", curObj.chapter.ToUpper(), 20, SZUI.Teal, new Vector2(0, 1), new Vector2(46, -40), new Vector2(680, 28), TextAlignmentOptions.TopLeft, FontStyles.Bold, new Vector2(0, 1)).characterSpacing = 5f;
        SZUI.Text(focus, "Now", curObj.Title(w), 46, SZUI.Cream, new Vector2(0, 1), new Vector2(46, -80), new Vector2(680, 140), TextAlignmentOptions.TopLeft, FontStyles.Italic, new Vector2(0, 1));
        var tr = ObjectiveTracker.Instance;
        bool due = tr != null && tr.HintDue;
        SZUI.Text(focus, "HintHead", "HINT", 18, SZUI.Teal, new Vector2(0, 1), new Vector2(46, -260), new Vector2(680, 24), TextAlignmentOptions.TopLeft, FontStyles.Bold, new Vector2(0, 1)).characterSpacing = 5f;
        SZUI.Text(focus, "Hint", !SubjectZeroSettings.Hints ? "Hints are turned off in Options." : due ? curObj.hint : "If you are stuck for a while, a hint appears here.",
                  26, due ? SZUI.Cream : SZUI.Grey, new Vector2(0, 1), new Vector2(46, -292), new Vector2(680, 140), TextAlignmentOptions.TopLeft, FontStyles.Italic, new Vector2(0, 1));
        SZUI.Text(focus, "Side", "SIDE\n<size=26><color=#FFF4D6><i>Lost marbles: " + Marbles.Found(w) + " / " + Marbles.Total + "</i></color></size>\n<size=26><color=#FFF4D6><i>Documents and tapes: " + w.documents + "</i></color></size>",
                  18, SZUI.Teal, new Vector2(0, 0), new Vector2(46, 40), new Vector2(680, 140), TextAlignmentOptions.BottomLeft, FontStyles.Bold, new Vector2(0, 0));

        // right: the log, chapter by chapter, up to the current objective
        float y = -6;
        string chapter = null;
        int first = Mathf.Max(0, cur - 12);
        for (int i = first; i <= cur; i++)
        {
            var o = Objectives.All[i];
            if (o.chapter != chapter)
            {
                chapter = o.chapter;
                SZUI.Text(p, "Ch", chapter.ToUpper(), 18, SZUI.Teal, new Vector2(0, 1), new Vector2(820, y), new Vector2(760, 26), TextAlignmentOptions.TopLeft, FontStyles.Bold, new Vector2(0, 1)).characterSpacing = 5f;
                y -= 34;
            }
            bool done = i < cur;
            if (done) SZUI.Img(p, "Tick", SZUI.Teal, new Vector2(0, 1), new Vector2(822, y - 4), new Vector2(22, 22), SZUI.Check(), new Vector2(0, 1));
            else SZUI.Img(p, "Now", SZUI.Accent, new Vector2(0, 1), new Vector2(824, y - 6), new Vector2(18, 18), SZUI.Diamond(), new Vector2(0, 1));
            SZUI.Text(p, "O", done ? "<s>" + o.title + "</s>" : o.Title(w), 25, done ? new Color(SZUI.Grey.r, SZUI.Grey.g, SZUI.Grey.b, 0.7f) : SZUI.Cream,
                      new Vector2(0, 1), new Vector2(858, y), new Vector2(720, 34), TextAlignmentOptions.TopLeft, FontStyles.Italic, new Vector2(0, 1));
            y -= 38;
        }
    }

    void BuildMap(RectTransform p)
    {
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        SZUI.Text(p, "Wing", GameSession.WingName(scene).ToUpper(), 30, SZUI.Accent, new Vector2(0, 1), new Vector2(20, 0), new Vector2(600, 40), TextAlignmentOptions.TopLeft, FontStyles.Bold | FontStyles.Italic, new Vector2(0, 1));
        var info = MapLibrary.Get(scene);
        if (info != null) SZUI.Text(p, "Explored", Mathf.RoundToInt(MapFog.ExploredFraction(info) * 100f) + "% explored", 20, SZUI.Grey, new Vector2(0, 1), new Vector2(20, -44), new Vector2(400, 28), TextAlignmentOptions.TopLeft, FontStyles.Italic, new Vector2(0, 1));
        var legend = SZUI.Rect(p, "Legend", new Vector2(0, 0), new Vector2(20, 10), new Vector2(330, 160), new Vector2(0, 0));
        SZUI.Img(legend, "You", SZUI.Cream, new Vector2(0, 1), new Vector2(0, 0), new Vector2(24, 24), SZUI.Arrow(), new Vector2(0, 1));
        SZUI.Text(legend, "YouT", "You", 20, SZUI.Cream, new Vector2(0, 1), new Vector2(40, 0), new Vector2(280, 26), TextAlignmentOptions.TopLeft, FontStyles.Italic, new Vector2(0, 1));
        SZUI.Img(legend, "Obj", SZUI.Accent, new Vector2(0, 1), new Vector2(0, -40), new Vector2(24, 24), SZUI.Diamond(), new Vector2(0, 1));
        SZUI.Text(legend, "ObjT", "Objective", 20, SZUI.Cream, new Vector2(0, 1), new Vector2(40, -40), new Vector2(280, 26), TextAlignmentOptions.TopLeft, FontStyles.Italic, new Vector2(0, 1));
        SZUI.Img(legend, "Exit", SZUI.Teal, new Vector2(0, 1), new Vector2(4, -84), new Vector2(16, 16), SZUI.Solid(), new Vector2(0, 1));
        SZUI.Text(legend, "ExitT", "Way to another wing", 20, SZUI.Cream, new Vector2(0, 1), new Vector2(40, -80), new Vector2(280, 26), TextAlignmentOptions.TopLeft, FontStyles.Italic, new Vector2(0, 1));
        var holder = SZUI.Rect(p, "MapHolder", new Vector2(1, 0.5f), new Vector2(-10, -10), new Vector2(1220, 680), new Vector2(1, 0.5f));
        var view = MapView.Build(holder, new Vector2(1200, 670));
        view.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
    }

    void BuildCollection(RectTransform p)
    {
        var w = WorldState.Capture();
        SZUI.Text(p, "MarblesHead", "LOST MARBLES   <color=#FFF4D6>" + Marbles.Found(w) + " / " + Marbles.Total + "</color>", 22, SZUI.Teal, new Vector2(0, 1), new Vector2(20, 0), new Vector2(760, 30), TextAlignmentOptions.TopLeft, FontStyles.Bold, new Vector2(0, 1)).characterSpacing = 4f;
        SZUI.Text(p, "MarblesSub", "Twelve glass marbles, two in every wing. Somebody kept them hidden.", 20, SZUI.Grey, new Vector2(0, 1), new Vector2(20, -34), new Vector2(760, 30), TextAlignmentOptions.TopLeft, FontStyles.Italic, new Vector2(0, 1));
        for (int i = 1; i <= Marbles.Total; i++)
        {
            int cx = (i - 1) % 4, cy = (i - 1) / 4;
            var s = SZUI.Rect(p, "M" + i, new Vector2(0, 1), new Vector2(20 + cx * 186, -80 - cy * 186), new Vector2(170, 170), new Vector2(0, 1));
            bool got = w.Has(Marbles.Id(i));
            SZUI.FillImg(s, "B", new Color(0, 0, 0, 0.3f));
            var fr = SZUI.FillImg(s, "F", got ? SZUI.Teal : SZUI.TealDim); fr.sprite = SZUI.Outline(); fr.type = Image.Type.Sliced;
            if (got) { var ic = SZUI.Img(s, "I", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(120, 120), Items.Icon("marble_" + Marbles.Colour(i)), new Vector2(0.5f, 0.5f)); ic.preserveAspect = true; }
            else SZUI.Text(s, "Q", "?", 60, SZUI.TealDim, new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(120, 100), TextAlignmentOptions.Center, FontStyles.Bold, new Vector2(0.5f, 0.5f));
            SZUI.Text(s, "N", "No. " + i, 16, SZUI.Grey, new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(160, 22), TextAlignmentOptions.Bottom, FontStyles.Italic, new Vector2(0.5f, 0));
        }
        BuildTrophyList(p, new Vector2(800, 0), 790, 680);
    }

    /// <summary>The trophy list (also used by the main menu's Extras screen).</summary>
    public static void BuildTrophyList(RectTransform p, Vector2 topLeft, float width, float height)
    {
        SZUI.Text(p, "TrophiesHead", "TROPHIES   <color=#FFF4D6>" + Trophies.EarnedCount + " / " + Trophies.All.Count + "</color>", 22, SZUI.Teal, new Vector2(0, 1), topLeft, new Vector2(width, 30), TextAlignmentOptions.TopLeft, FontStyles.Bold, new Vector2(0, 1)).characterSpacing = 4f;
        float rowH = Mathf.Min(64f, (height - 44f) / Trophies.All.Count);
        for (int i = 0; i < Trophies.All.Count; i++)
        {
            var t = Trophies.All[i];
            bool got = Trophies.Has(t.id);
            var r = SZUI.Rect(p, "T" + i, new Vector2(0, 1), topLeft + new Vector2(0, -44 - i * rowH), new Vector2(width, rowH - 6), new Vector2(0, 1));
            SZUI.FillImg(r, "B", got ? new Color(SZUI.Teal.r, SZUI.Teal.g, SZUI.Teal.b, 0.12f) : new Color(0, 0, 0, 0.25f));
            var medal = SZUI.Img(r, "Medal", got ? Color.white : new Color(1, 1, 1, 0.18f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(rowH - 12, rowH - 12), Items.Icon("medal_" + t.tier.ToString().ToLower()), new Vector2(0, 0.5f));
            medal.preserveAspect = true;
            string name = !got && t.secret ? "???" : t.name;
            string desc = !got && t.secret ? "A secret trophy." : t.description;
            SZUI.Text(r, "N", name, Mathf.Min(24, rowH * 0.42f), got ? SZUI.Cream : SZUI.Grey, new Vector2(0, 1), new Vector2(rowH + 6, -2), new Vector2(width * 0.45f, rowH * 0.6f), TextAlignmentOptions.TopLeft, FontStyles.Italic | (got ? FontStyles.Bold : 0), new Vector2(0, 1)).textWrappingMode = TextWrappingModes.NoWrap;
            SZUI.Text(r, "D", desc, Mathf.Min(19, rowH * 0.34f), SZUI.Grey, new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(width * 0.5f - 20, rowH - 8), TextAlignmentOptions.Right, FontStyles.Italic, new Vector2(1, 0.5f));
        }
    }
}
