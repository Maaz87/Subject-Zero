using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Adds Load Game and Extras to the main menu (cloned from its own buttons, so they look the same) and opens
/// the Options screen over the menu. Installed by SZRuntime whenever the MainMenu scene loads.
/// </summary>
public class MainMenuExtras : MonoBehaviour
{
    Canvas overlay;
    GameObject screen;

    public static void Install()
    {
        var menu = FindFirstObjectByType<SubjectZeroMainMenu>();
        if (menu == null || menu.GetComponent<MainMenuExtras>() != null) return;
        menu.gameObject.AddComponent<MainMenuExtras>().Setup(menu);
    }

    void Setup(SubjectZeroMainMenu menu)
    {
        var panel = GameObject.Find("MainMenuPanel");
        if (panel == null) return;
        var buttons = panel.GetComponentsInChildren<Button>(true).OrderByDescending(b => ((RectTransform)b.transform).anchoredPosition.y).ToList();
        var cont = buttons.FirstOrDefault(b => b.name.Contains("Continue"));
        var settings = buttons.FirstOrDefault(b => b.name.Contains("Settings"));
        if (cont == null || buttons.Count < 3) return;

        var load = Clone(cont, "LoadGameButton", "Load Game", OpenLoad);
        load.interactable = SaveSystem.List().Any(s => s.exists && !s.damaged);
        foreach (var l in load.GetComponentsInChildren<TMP_Text>(true)) l.alpha = load.interactable ? 1f : 0.35f;
        var extras = Clone(cont, "ExtrasButton", "Extras", OpenExtras);
        extras.interactable = true;
        foreach (var l in extras.GetComponentsInChildren<TMP_Text>(true)) l.alpha = 1f;
        if (settings != null) { settings.onClick.RemoveAllListeners(); settings.onClick.AddListener(OpenOptions); }

        // order: New Game, Continue, Load Game, Settings, Extras, then the rest (Credits, Exit)
        var order = new List<Button>();
        foreach (var b in buttons)
        {
            order.Add(b);
            if (b == cont) order.Add(load);
            if (b == settings) order.Add(extras);
        }
        if (settings == null) order.Insert(order.IndexOf(load) + 1, extras);
        float top = ((RectTransform)buttons[0].transform).anchoredPosition.y;
        float step = buttons.Count > 1 ? (top - ((RectTransform)buttons[buttons.Count - 1].transform).anchoredPosition.y) / (buttons.Count - 1) : 70f;
        step *= 0.8f;
        for (int i = 0; i < order.Count; i++)
        {
            var rt = (RectTransform)order[i].transform;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, top - i * step);
            rt.localScale = new Vector3(1f, 0.88f, 1f);
            foreach (var t in rt.GetComponentsInChildren<TMP_Text>(true)) t.rectTransform.localScale = new Vector3(1f, 1f / 0.88f, 1f);
        }

        overlay = SZUI.MakeCanvas("SZ Menu Overlay", 120, transform);
        overlay.gameObject.SetActive(false);
    }

    Button Clone(Button src, string name, string label, UnityEngine.Events.UnityAction act)
    {
        var go = Instantiate(src.gameObject, src.transform.parent);
        go.name = name;
        var b = go.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(act);
        foreach (var t in go.GetComponentsInChildren<TMP_Text>(true)) t.text = label;
        return b;
    }

    RectTransform OpenScreen()
    {
        if (screen != null) Destroy(screen);
        overlay.gameObject.SetActive(true);
        var rt = SZUI.Fill(overlay.transform, "Screen");
        screen = rt.gameObject;
        SZUI.FillImg(rt, "Dim", new Color(0.005f, 0.012f, 0.015f, 0.9f)).raycastTarget = true;
        var art = SZUI.MenuBackground();
        if (art != null) { var bg = SZUI.FillImg(rt, "Art", new Color(1, 1, 1, 0.35f)); bg.sprite = art; }
        SZUI.EnsureEventSystem();
        return rt;
    }

    void Close()
    {
        if (screen != null) Destroy(screen);
        screen = null;
        overlay.gameObject.SetActive(false);
        var menu = GetComponent<SubjectZeroMainMenu>();
        if (menu != null) menu.RefreshContinue();
    }

    void OpenOptions() { var rt = OpenScreen(); OptionsScreen.Build(rt, Close); }

    void OpenLoad()
    {
        var rt = OpenScreen();
        SlotScreen.Build(rt, SlotScreen.Mode.Load, Close, slot =>
        {
            if (SaveSystem.Load(slot)) { overlay.gameObject.SetActive(false); }
        });
    }

    void OpenExtras()
    {
        var rt = OpenScreen();
        var card = SZUI.Card(rt, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 940));
        card.pivot = new Vector2(0.5f, 0.5f); card.anchoredPosition = Vector2.zero;
        SZUI.Text(card, "Patient", "PATIENT NO. 14", 24, SZUI.Cream, new Vector2(0, 1), new Vector2(64, -40), new Vector2(500, 32), TextAlignmentOptions.TopLeft, FontStyles.Italic);
        var t = SZUI.Title(card, "EXTRAS", new Vector2(0, 1), new Vector2(60, -78), 70); t.rectTransform.pivot = new Vector2(0, 1);
        var body = SZUI.Rect(card, "Body", new Vector2(0, 1), new Vector2(64, -190), new Vector2(1372, 640), new Vector2(0, 1));
        // left: marbles found in any playthrough, endings seen
        var prof = Profile.Data;
        SZUI.Text(body, "MH", "LOST MARBLES   <color=#FFF4D6>" + prof.marbles.Count + " / " + Marbles.Total + "</color>", 22, SZUI.Teal, new Vector2(0, 1), Vector2.zero, new Vector2(600, 30), TextAlignmentOptions.TopLeft, FontStyles.Bold, new Vector2(0, 1)).characterSpacing = 4f;
        for (int i = 1; i <= Marbles.Total; i++)
        {
            int cx = (i - 1) % 4, cy = (i - 1) / 4;
            var s = SZUI.Rect(body, "M" + i, new Vector2(0, 1), new Vector2(cx * 140, -44 - cy * 140), new Vector2(128, 128), new Vector2(0, 1));
            bool got = prof.marbles.Contains(Marbles.Id(i));
            SZUI.FillImg(s, "B", new Color(0, 0, 0, 0.3f));
            var fr = SZUI.FillImg(s, "F", got ? SZUI.Teal : SZUI.TealDim); fr.sprite = SZUI.Outline(); fr.type = Image.Type.Sliced;
            if (got) { var ic = SZUI.Img(s, "I", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100), Items.Icon("marble_" + Marbles.Colour(i)), new Vector2(0.5f, 0.5f)); ic.preserveAspect = true; }
            else SZUI.Text(s, "Q", "?", 50, SZUI.TealDim, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 80), TextAlignmentOptions.Center, FontStyles.Bold, new Vector2(0.5f, 0.5f));
        }
        string[] endNames = { "It was heavy. It was his.", "No one called him Cal again.", "He walked out." };
        var sb = new System.Text.StringBuilder("ENDINGS SEEN   <color=#FFF4D6>" + prof.endings.Count + " / 3</color>\n");
        for (int e = 1; e <= 3; e++) sb.Append("<size=22><i><color=").Append(prof.endings.Contains(e) ? "#FFF4D6>" + endNames[e - 1] : "#6c7a7a>???").Append("</color></i></size>\n");
        SZUI.Text(body, "Endings", sb.ToString(), 22, SZUI.Teal, new Vector2(0, 1), new Vector2(0, -490), new Vector2(560, 150), TextAlignmentOptions.TopLeft, FontStyles.Bold, new Vector2(0, 1));
        GameMenu.BuildTrophyList(body, new Vector2(620, 0), 752, 640);
        var back = SZUI.Button(card, "BACK", Close, new Vector2(0, 0), Vector2.zero, new Vector2(220, 58), 26);
        var br = back.GetComponent<RectTransform>(); br.pivot = new Vector2(0, 0); br.anchoredPosition = new Vector2(64, 36);
        rt.gameObject.AddComponent<SubjectZero.UI.EscBack>().onBack = Close;
        SZUI.Select(back);
    }
}
