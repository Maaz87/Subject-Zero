using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Save or load screen: the autosave and three manual slots, each with its thumbnail, wing, chapter, objective,
/// play time and date. Saving over a slot and deleting one ask first.
/// </summary>
public class SlotScreen : MonoBehaviour
{
    public enum Mode { Save, Load }
    Mode mode;
    RectTransform root, list;
    Action onBack;
    Action<string> onLoaded;
    ConfirmDialog confirm;
    TextMeshProUGUI status;

    public static SlotScreen Build(Transform parent, Mode mode, Action onBack, Action<string> onLoaded = null)
    {
        var rt = SZUI.Fill(parent, mode == Mode.Save ? "SaveScreen" : "LoadScreen");
        var s = rt.gameObject.AddComponent<SlotScreen>();
        s.root = rt; s.mode = mode; s.onBack = onBack; s.onLoaded = onLoaded;
        s.Setup();
        return s;
    }

    void Setup()
    {
        var card = SZUI.Card(root, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320, 920));
        card.pivot = new Vector2(0.5f, 0.5f); card.anchoredPosition = Vector2.zero;
        SZUI.Text(card, "Patient", "PATIENT NO. 14", 24, SZUI.Cream, new Vector2(0, 1), new Vector2(64, -40), new Vector2(500, 32), TextAlignmentOptions.TopLeft, FontStyles.Italic);
        var t = SZUI.Title(card, mode == Mode.Save ? "SAVE GAME" : "LOAD GAME", new Vector2(0, 1), new Vector2(60, -78), 70); t.rectTransform.pivot = new Vector2(0, 1);
        list = SZUI.Rect(card, "Slots", new Vector2(0.5f, 1), new Vector2(0, -196), new Vector2(1190, 600), new Vector2(0.5f, 1));
        var back = SZUI.Button(card, "BACK", () => onBack?.Invoke(), new Vector2(0, 0), Vector2.zero, new Vector2(220, 58), 26);
        var br = back.GetComponent<RectTransform>(); br.pivot = new Vector2(0, 0); br.anchoredPosition = new Vector2(64, 36);
        status = SZUI.Text(card, "Status", "", 22, SZUI.Accent, new Vector2(1, 0), new Vector2(-64, 50), new Vector2(700, 32), TextAlignmentOptions.BottomRight, FontStyles.Italic, new Vector2(1, 0));
        confirm = ConfirmDialog.Build(root);
        Refresh();
    }

    void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame && !confirm.IsOpen && confirm.ClosedFrame != Time.frameCount) onBack?.Invoke();
    }

    public void Refresh()
    {
        SZUI.ClearChildren(list);
        var holder = SZUI.Rect(list, "Rows", new Vector2(0.5f, 1), Vector2.zero, list.sizeDelta, new Vector2(0.5f, 1));
        var slots = SaveSystem.List();
        Selectable first = null;
        float y = 0;
        foreach (var info in slots)
        {
            if (mode == Mode.Save && (info.slot == SaveSystem.Auto || info.slot == SaveSystem.Quick)) continue;   // written by checkpoints and F5 only
            var row = Row(holder, info, y, ref first);
            y -= mode == Mode.Load ? 120 : 148;
        }
        SZUI.Select(first);
    }

    Selectable Row(RectTransform p, SlotInfo info, float y, ref Selectable first)
    {
        float rowH = mode == Mode.Load ? 112f : 136f;
        var r = SZUI.Rect(p, "Slot_" + info.slot, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(1190, rowH), new Vector2(0.5f, 1));
        SZUI.FillImg(r, "Back", new Color(0.02f, 0.05f, 0.06f, 0.55f));
        var thumbFrame = SZUI.Img(r, "Thumb", new Color(0.05f, 0.09f, 0.1f, 1f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(rowH * 1.6f, rowH - 16f), null, new Vector2(0, 0.5f));
        if (info.ThumbnailPath != null)
        {
            var tex = new Texture2D(2, 2);
            if (tex.LoadImage(File.ReadAllBytes(info.ThumbnailPath)))
            {
                var raw = SZUI.Fill(thumbFrame.transform, "Img").gameObject.AddComponent<RawImage>();
                raw.texture = tex; raw.raycastTarget = false;
            }
        }
        SZUI.Text(r, "SlotName", info.Title, 20, SZUI.Teal, new Vector2(0, 1), new Vector2(236, -12), new Vector2(300, 26), TextAlignmentOptions.TopLeft, FontStyles.Bold).characterSpacing = 5f;
        if (!info.exists)
            SZUI.Text(r, "Empty", "Empty slot", 30, SZUI.Grey, new Vector2(0, 1), new Vector2(236, -46), new Vector2(560, 40), TextAlignmentOptions.TopLeft, FontStyles.Italic);
        else if (info.damaged)
            SZUI.Text(r, "Damaged", "This save is damaged and cannot be loaded.", 26, SZUI.Blood, new Vector2(0, 1), new Vector2(236, -46), new Vector2(700, 40), TextAlignmentOptions.TopLeft, FontStyles.Italic);
        else
        {
            var d = info.data;
            SZUI.Text(r, "Wing", GameSession.WingName(d.sceneName), 32, SZUI.Cream, new Vector2(0, 1), new Vector2(236, -40), new Vector2(560, 40), TextAlignmentOptions.TopLeft, FontStyles.Italic);
            SZUI.Text(r, "Obj", (string.IsNullOrEmpty(d.chapter) ? "" : d.chapter + "  //  ") + d.objective, 19, SZUI.Grey, new Vector2(0, 1), new Vector2(236, -84), new Vector2(560, 44), TextAlignmentOptions.TopLeft);
            var local = info.savedAtUtc.ToLocalTime();
            SZUI.Text(r, "Meta", local.ToString("d MMM yyyy  HH:mm") + "\n<color=#87D9D4>" + GameSession.FormatTime(d.playTime) + "</color>  played   " + new[] { "Easy", "Normal", "Hard" }[Mathf.Clamp(d.difficulty, 0, 2)],
                      19, SZUI.Grey, new Vector2(1, 1), new Vector2(-360, -16), new Vector2(300, 60), TextAlignmentOptions.TopRight);
        }

        SZButton main = null;
        if (mode == Mode.Save)
            main = Btn(r, info.exists ? "OVERWRITE" : "SAVE", () =>
            {
                if (info.exists) confirm.Ask("Save over " + info.Title + "?", "The game already saved there will be replaced.", "SAVE", () => DoSave(info.slot));
                else DoSave(info.slot);
            }, -160);
        else
        {
            main = Btn(r, "LOAD", () => DoLoad(info.slot), -160);
            main.interactable = info.exists && !info.damaged;
        }
        if (info.exists)
            Btn(r, "DELETE", () => confirm.Ask("Delete " + info.Title + "?", "This cannot be undone.", "DELETE", () => { SaveSystem.Delete(info.slot); Refresh(); }), -16);
        if (first == null && main.interactable) first = main;
        return main;
    }

    static SZButton Btn(RectTransform r, string label, Action a, float x)
    {
        var b = SZUI.Button(r, label, a, new Vector2(1, 0.5f), Vector2.zero, new Vector2(136, 50), 19);
        var rt = b.GetComponent<RectTransform>(); rt.pivot = new Vector2(1, 0.5f); rt.anchoredPosition = new Vector2(x, 0);
        return b;
    }

    void DoSave(string slot)
    {
        bool ok = SaveSystem.SaveTo(slot, "manual");
        status.text = ok ? "Saved to " + (slot == "auto" ? "autosave" : "slot " + slot.Substring(4)) + "." : "Could not save: " + SaveSystem.LastError;
        Refresh();
    }

    void DoLoad(string slot)
    {
        if (onLoaded != null) onLoaded(slot);
        else SaveSystem.Load(slot);
    }
}

/// <summary>A yes/no box over the current screen.</summary>
public class ConfirmDialog : MonoBehaviour
{
    RectTransform root;
    TextMeshProUGUI title, body;
    SZButton yes, no;
    Action onYes;
    public bool IsOpen => root.gameObject.activeSelf;
    public int ClosedFrame { get; private set; } = -1;

    public static ConfirmDialog Build(Transform parent)
    {
        var rt = SZUI.Fill(parent, "Confirm");
        var d = rt.gameObject.AddComponent<ConfirmDialog>();
        d.root = rt;
        SZUI.FillImg(rt, "Dim", new Color(0, 0, 0, 0.7f)).raycastTarget = true;
        var card = SZUI.Card(rt, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 340), new Color(0.06f, 0.13f, 0.14f, 0.97f));
        card.pivot = new Vector2(0.5f, 0.5f); card.anchoredPosition = Vector2.zero;
        d.title = SZUI.Text(card, "T", "", 40, SZUI.Accent, new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(760, 54), TextAlignmentOptions.Top, FontStyles.Bold | FontStyles.Italic, new Vector2(0.5f, 1));
        d.body = SZUI.Text(card, "B", "", 24, SZUI.Cream, new Vector2(0.5f, 1), new Vector2(0, -112), new Vector2(760, 90), TextAlignmentOptions.Top, FontStyles.Italic, new Vector2(0.5f, 1));
        d.no = SZUI.Button(card, "CANCEL", d.Cancel, new Vector2(0.5f, 0), new Vector2(-140, 40), new Vector2(240, 58), 24);
        d.yes = SZUI.Button(card, "YES", () => { var a = d.onYes; d.Hide(); a?.Invoke(); }, new Vector2(0.5f, 0), new Vector2(140, 40), new Vector2(240, 58), 24);
        d.no.GetComponent<RectTransform>().pivot = d.yes.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0);
        d.no.GetComponent<RectTransform>().anchoredPosition = new Vector2(-140, 40);
        d.yes.GetComponent<RectTransform>().anchoredPosition = new Vector2(140, 40);
        rt.gameObject.SetActive(false);
        return d;
    }

    public void Ask(string t, string b, string yesLabel, Action yesAction)
    {
        title.text = t; body.text = b; yes.label.text = yesLabel; onYes = yesAction;
        root.gameObject.SetActive(true);
        root.SetAsLastSibling();
        SZUI.Select(no);
    }

    void Cancel() { Hide(); }
    void Hide() { root.gameObject.SetActive(false); ClosedFrame = Time.frameCount; }

    void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) Cancel();
    }
}
