using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Options in four tabs (Gameplay, Controls, Video, Audio), used from the main menu and the pause menu.
/// Every value is stored by SubjectZeroSettings (PlayerPrefs) and applied at once.
/// </summary>
public class OptionsScreen : MonoBehaviour
{
    static readonly string[] Tabs = { "GAMEPLAY", "CONTROLS", "VIDEO", "AUDIO" };
    RectTransform root, page;
    SZButton[] tabButtons;
    int tab;
    Action onBack;
    Selectable first;

    public static OptionsScreen Build(Transform parent, Action onBack)
    {
        var rt = SZUI.Fill(parent, "Options");
        var o = rt.gameObject.AddComponent<OptionsScreen>();
        o.root = rt; o.onBack = onBack;
        o.Setup();
        return o;
    }

    void Setup()
    {
        var card = SZUI.Card(root, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320, 900));
        card.pivot = new Vector2(0.5f, 0.5f); card.anchoredPosition = Vector2.zero;
        SZUI.Text(card, "Patient", "PATIENT NO. 14", 24, SZUI.Cream, new Vector2(0, 1), new Vector2(64, -40), new Vector2(500, 32), TextAlignmentOptions.TopLeft, FontStyles.Italic);
        var t = SZUI.Title(card, "OPTIONS", new Vector2(0, 1), new Vector2(60, -78), 70); t.rectTransform.pivot = new Vector2(0, 1);
        tabButtons = new SZButton[Tabs.Length];
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            var b = SZUI.Button(card, Tabs[i], () => Show(idx), new Vector2(0, 1), new Vector2(64 + i * 252, -190), new Vector2(236, 54), 22);
            var r = b.GetComponent<RectTransform>(); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(64 + i * 252, -190);
            tabButtons[i] = b;
        }
        SZUI.Line(card, new Vector2(0.5f, 1), new Vector2(0, -262), 1190, SZUI.TealDim);
        page = SZUI.Rect(card, "Page", new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(1190, 500), new Vector2(0.5f, 1));
        var back = SZUI.Button(card, "BACK", Back, new Vector2(0, 0), new Vector2(64, 44), new Vector2(220, 58), 26);
        var br = back.GetComponent<RectTransform>(); br.pivot = new Vector2(0, 0); br.anchoredPosition = new Vector2(64, 44);
        var def = SZUI.Button(card, "DEFAULTS", () => { SubjectZeroSettings.ResetAll(); PlayerPrefs.Save(); SZRuntime.ApplySettingsNow(); Show(tab); }, new Vector2(1, 0), new Vector2(-64, 44), new Vector2(240, 58), 26);
        var dr = def.GetComponent<RectTransform>(); dr.pivot = new Vector2(1, 0); dr.anchoredPosition = new Vector2(-64, 44);
        SZUI.EnsureEventSystem();
        Show(0);
    }

    void Back() { PlayerPrefs.Save(); onBack?.Invoke(); }

    void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null) return;
        if (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) { Back(); return; }
        if (kb.qKey.wasPressedThisFrame) Show((tab + Tabs.Length - 1) % Tabs.Length);
        if (kb.eKey.wasPressedThisFrame) Show((tab + 1) % Tabs.Length);
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && first != null) SZUI.Select(first);
    }

    void Show(int i)
    {
        tab = i;
        for (int k = 0; k < tabButtons.Length; k++) tabButtons[k].SetToggled(k == i);
        SZUI.ClearChildren(page);
        var holder = SZUI.Rect(page, "Rows", new Vector2(0.5f, 1), Vector2.zero, page.sizeDelta, new Vector2(0.5f, 1));
        y = 0; first = null;
        switch (i)
        {
            case 0:
                Segments(holder, "Difficulty", "Changes enemies and resources, never the story.", new[] { "EASY", "NORMAL", "HARD" }, SubjectZeroSettings.Difficulty, v => SubjectZeroSettings.Difficulty = v);
                Segments(holder, "Subtitles", "Shown for all voices and tapes.", new[] { "ON", "OFF" }, SubjectZeroSettings.Subtitles ? 0 : 1, v => SubjectZeroSettings.Subtitles = v == 0);
                Segments(holder, "Subtitle size", null, new[] { "SMALL", "MEDIUM", "LARGE" }, SubjectZeroSettings.SubtitleSize, v => SubjectZeroSettings.SubtitleSize = v);
                Segments(holder, "Objective hints", "A hint appears in the journal after a few minutes stuck.", new[] { "ON", "OFF" }, SubjectZeroSettings.Hints ? 0 : 1, v => SubjectZeroSettings.Hints = v == 0);
                Segments(holder, "Objective on screen", "The goal, top left, when you need it: press J, come near it, or stay stuck a while.", new[] { "ON", "OFF" }, SubjectZeroSettings.ObjectiveOnHud ? 0 : 1, v => SubjectZeroSettings.ObjectiveOnHud = v == 0);
                Segments(holder, "Crosshair", "Off: only shown when you can use something.", new[] { "ON", "OFF" }, SubjectZeroSettings.Crosshair ? 0 : 1, v => SubjectZeroSettings.Crosshair = v == 0);
                break;
            case 1:
                SliderRow(holder, "Mouse sensitivity", null, SubjectZeroSettings.Sensitivity, 1, 100, v => SubjectZeroSettings.Sensitivity = v);
                Segments(holder, "Invert look", null, new[] { "OFF", "ON" }, SubjectZeroSettings.InvertY ? 1 : 0, v => SubjectZeroSettings.InvertY = v == 1);
                var keys = SZUI.Text(holder, "Keys", ControlsText(), 21, SZUI.Cream, new Vector2(0, 1), new Vector2(40, y - 10), new Vector2(1110, 300), TextAlignmentOptions.TopLeft, FontStyles.Normal, new Vector2(0, 1));
                keys.lineSpacing = 6f;
                break;
            case 2:
                Segments(holder, "Graphics preset", "Low runs on a low-end laptop.", new[] { "LOW", "MEDIUM", "HIGH" }, SubjectZeroSettings.Graphics, v => SubjectZeroSettings.Graphics = v);
                Segments(holder, "Display", null, new[] { "FULLSCREEN", "WINDOWED" }, SubjectZeroSettings.DisplayMode, v => SubjectZeroSettings.DisplayMode = v);
                Cycler(holder, "Resolution", ResolutionNames(), ResolutionIndexForUI(), v => SubjectZeroSettings.ResolutionIndex = v - 1);
                Segments(holder, "V-sync", null, new[] { "ON", "OFF" }, SubjectZeroSettings.VSync ? 0 : 1, v => SubjectZeroSettings.VSync = v == 0);
                SliderRow(holder, "Field of view", null, SubjectZeroSettings.FieldOfView, 60, 100, v => { SubjectZeroSettings.FieldOfView = v; SZRuntime.ApplySettingsNow(); });
                SliderRow(holder, "Brightness", "Raise it if dark corners are pure black.", SubjectZeroSettings.Brightness, 0, 100, v => { SubjectZeroSettings.Brightness = v; SZRuntime.ApplySettingsNow(); });
                break;
            case 3:
                SliderRow(holder, "Master volume", null, SubjectZeroSettings.Master, 0, 100, v => SubjectZeroSettings.Master = v);
                SliderRow(holder, "Music volume", "Menus and ambience beds.", SubjectZeroSettings.Music, 0, 100, v => { SubjectZeroSettings.Music = v; SZRuntime.ApplySettingsNow(); });
                break;
        }
        SZUI.Select(first != null ? first : tabButtons[i]);
    }

    public static string ControlsText() =>
        "<color=#87D9D4>WASD</color>  move      <color=#87D9D4>Shift</color>  sprint      <color=#87D9D4>Mouse</color>  look      <color=#87D9D4>E</color>  interact / hold E\n" +
        "<color=#87D9D4>F</color>  flashlight      <color=#87D9D4>R</color>  swap battery      <color=#87D9D4>Left click</color>  throw the tin\n" +
        "<color=#87D9D4>Mouse wheel / 1-4</color>  item in hand      <color=#87D9D4>C</color>  crouch\n" +
        "<color=#87D9D4>I</color>  inventory      <color=#87D9D4>Tab</color>  files      <color=#87D9D4>J</color>  objectives      <color=#87D9D4>M</color>  map\n" +
        "<color=#87D9D4>Esc / P</color>  pause      <color=#87D9D4>Q / E</color>  change tab in menus      <color=#87D9D4>F5 / F9</color>  quicksave / quickload";

    // ------------------------------------------------------------------ rows

    float y;
    const float RowH = 82f;

    void Label(RectTransform p, string name, string sub)
    {
        SZUI.Text(p, "L_" + name, name, 30, Color.white, new Vector2(0, 1), new Vector2(40, y - (sub != null ? 6 : 18)), new Vector2(560, 40), TextAlignmentOptions.TopLeft, FontStyles.Normal, new Vector2(0, 1));
        if (sub != null) SZUI.Text(p, "S_" + name, sub, 18, SZUI.Grey, new Vector2(0, 1), new Vector2(42, y - 42), new Vector2(600, 26), TextAlignmentOptions.TopLeft, FontStyles.Normal, new Vector2(0, 1));
        SZUI.Line(p, new Vector2(0.5f, 1), new Vector2(0, y - RowH + 4), 1110, new Color(SZUI.Teal.r, SZUI.Teal.g, SZUI.Teal.b, 0.12f));
    }

    void Segments(RectTransform p, string name, string sub, string[] opts, int chosen, Action<int> set)
    {
        Label(p, name, sub);
        float w = opts.Length > 2 ? 160f : 190f;
        var buttons = new SZButton[opts.Length];
        for (int i = 0; i < opts.Length; i++)
        {
            int idx = i;
            var b = SZUI.Button(p, opts[i], () =>
            {
                set(idx); PlayerPrefs.Save(); SZRuntime.ApplySettingsNow();
                for (int k = 0; k < buttons.Length; k++) buttons[k].SetToggled(k == idx);
            }, new Vector2(1, 1), Vector2.zero, new Vector2(w, 50), 20);
            var r = b.GetComponent<RectTransform>(); r.pivot = new Vector2(1, 1);
            r.anchoredPosition = new Vector2(-40 - (opts.Length - 1 - i) * (w + 6), y - 14);
            b.SetToggled(i == chosen);
            buttons[i] = b;
            if (first == null) first = b;
        }
        y -= RowH;
    }

    void SliderRow(RectTransform p, string name, string sub, int value, int min, int max, Action<int> set)
    {
        Label(p, name, sub);
        var hit = SZUI.Rect(p, "Slider_" + name, new Vector2(1, 1), new Vector2(-150, y - 22), new Vector2(420, 36), new Vector2(1, 1));
        var hitImg = hit.gameObject.AddComponent<Image>(); hitImg.color = new Color(0, 0, 0, 0);
        var track = SZUI.Img(hit, "Track", new Color(1, 1, 1, 0.18f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 4));
        var fillArea = SZUI.Rect(hit, "FillArea", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 4));
        var fill = SZUI.Img(fillArea, "Fill", SZUI.Teal, new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 4), SZUI.Solid(), new Vector2(0, 0.5f));
        var handleArea = SZUI.Rect(hit, "HandleArea", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 36));
        var handle = SZUI.Img(handleArea, "Handle", SZUI.Teal, new Vector2(0, 0.5f), Vector2.zero, new Vector2(22, -14), SZUI.Diamond(), new Vector2(0.5f, 0.5f));
        var s = hit.gameObject.AddComponent<Slider>();
        s.transition = Selectable.Transition.ColorTint;
        s.targetGraphic = handle;
        var cb = s.colors; cb.normalColor = SZUI.Teal; cb.highlightedColor = SZUI.Accent; cb.selectedColor = SZUI.Accent; cb.pressedColor = Color.white; s.colors = cb;
        s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform;
        // fill and handle rects stretch with the value: anchors are driven by the Slider
        s.minValue = min; s.maxValue = max; s.wholeNumbers = true;
        s.SetValueWithoutNotify(value);
        var label = SZUI.Text(p, "V_" + name, value.ToString(), 28, SZUI.Accent, new Vector2(1, 1), new Vector2(-40, y - 20), new Vector2(90, 40), TextAlignmentOptions.TopRight, FontStyles.Bold, new Vector2(1, 1));
        s.onValueChanged.AddListener(v => { int iv = Mathf.RoundToInt(v); label.text = iv.ToString(); set(iv); PlayerPrefs.Save(); });
        if (first == null) first = s;
        y -= RowH;
    }

    void Cycler(RectTransform p, string name, string[] values, int index, Action<int> set)
    {
        Label(p, name, null);
        int cur = Mathf.Clamp(index, 0, values.Length - 1);
        TextMeshProUGUI val = null;
        var left = SZUI.Button(p, "<", () => { cur = (cur - 1 + values.Length) % values.Length; val.text = values[cur]; set(cur); PlayerPrefs.Save(); }, new Vector2(1, 1), Vector2.zero, new Vector2(56, 50), 24);
        var right = SZUI.Button(p, ">", () => { cur = (cur + 1) % values.Length; val.text = values[cur]; set(cur); PlayerPrefs.Save(); }, new Vector2(1, 1), Vector2.zero, new Vector2(56, 50), 24);
        var lr = left.GetComponent<RectTransform>(); lr.pivot = new Vector2(1, 1); lr.anchoredPosition = new Vector2(-40 - 56 - 300, y - 14);
        var rr = right.GetComponent<RectTransform>(); rr.pivot = new Vector2(1, 1); rr.anchoredPosition = new Vector2(-40, y - 14);
        val = SZUI.Text(p, "Val", values[cur], 24, SZUI.Teal, new Vector2(1, 1), new Vector2(-96, y - 22), new Vector2(300, 40), TextAlignmentOptions.Center, FontStyles.Italic, new Vector2(1, 1));
        if (first == null) first = left;
        y -= RowH;
    }

    static string[] ResolutionNames()
    {
        var list = new List<string> { "DESKTOP" };
        list.AddRange(Screen.resolutions.Select(r => r.width + " x " + r.height + "  " + Mathf.RoundToInt((float)r.refreshRateRatio.value) + "Hz"));
        return list.ToArray();
    }

    static int ResolutionIndexForUI() => SubjectZeroSettings.ResolutionIndex + 1;

    /// <summary>A barely-visible mark for the brightness row (like most games' gamma screen).</summary>
    void BrightnessMark(RectTransform p)
    {
        var mark = SZUI.Img(p, "Mark", new Color(0.035f, 0.045f, 0.05f, 1f), new Vector2(0, 1), new Vector2(640, -5 * RowH - 18), new Vector2(46, 46), SZUI.Diamond(), new Vector2(0, 1));
        mark.raycastTarget = false;
    }
}
