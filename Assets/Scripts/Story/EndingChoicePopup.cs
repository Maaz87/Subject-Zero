using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The ending choice, made plain: when the three final actions unlock (after The Other's last line), a Canvas
/// panel lists them and what each one is in the room. Click one to choose it (the same as holding E at it), or
/// "Not yet" to look around first; Tab brings the panel back. Holding E at the dials, leads or tapes still works.
/// Put it next to the EndingController. Logic only: the panel fades in with the shared SZFadeIn Animator.
/// </summary>
public class EndingChoicePopup : MonoBehaviour
{
    public EndingController endings;
    [Tooltip("One line per choice, in the same order as the EndingController's choices: where it is in the room.")]
    public string[] where = { "The dials on the console", "The leads on the table", "The tape stack marked S.V." };
    public string title = "DECIDE";
    [TextArea] public string intro = "Three things in this room can end this. Choose one. It cannot be undone.";

    GameObject panel;
    bool shownOnce, chosen;

    void Awake() { if (endings == null) endings = GetComponent<EndingController>(); }

    bool Available()
    {
        if (endings == null || endings.choices == null || endings.choices.Length == 0) return false;
        foreach (var c in endings.choices) if (c == null || !c.IsAvailable) return false;
        return true;
    }

    void Update()
    {
        if (chosen) return;
        bool ready = Available();
        if (!ready) { if (panel != null && panel.activeSelf) Hide(); return; }
        if (!shownOnce) { shownOnce = true; Show(); return; }
        if ((panel == null || !panel.activeSelf) && Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) Show();
    }

    void Build()
    {
        var canvas = SZUI.MakeCanvas("Ending choice", 60, transform);
        panel = canvas.gameObject;
        panel.AddComponent<CanvasGroup>();
        SZUI.FillImg(panel.transform, "Dim", new Color(0f, 0f, 0f, 0.55f));
        var card = SZUI.Card(panel.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 620f), SZUI.PanelDeep);
        SZUI.Text(card, "Title", title, 60f, SZUI.Accent, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(800f, 80f), TextAlignmentOptions.Center, FontStyles.Bold | FontStyles.Italic);
        SZUI.Text(card, "Intro", intro, 26f, SZUI.Cream, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(780f, 70f), TextAlignmentOptions.Center);
        for (int i = 0; i < endings.choices.Length; i++)
        {
            var c = endings.choices[i]; int k = i;
            float y = -250f - i * 105f;
            SZUI.Button(card, c.label, () => Choose(k), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(620f, 64f), 32f);
            SZUI.Text(card, "Where" + i, i < where.Length ? where[i] : "", 20f, SZUI.Grey, new Vector2(0.5f, 1f), new Vector2(0f, y - 44f), new Vector2(620f, 30f), TextAlignmentOptions.Center, FontStyles.Italic);
        }
        SZUI.Button(card, "Not yet", Hide, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(260f, 50f), 24f);
        SZUI.Text(card, "Hint", "Tab opens this again. You can also hold E at any of them.", 18f, SZUI.TealDim, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(780f, 26f), TextAlignmentOptions.Center);
    }

    void Show()
    {
        if (panel == null) Build();
        panel.SetActive(true);
        SZUI.EnsureEventSystem();
        SZAnim.Play(panel, "SZFadeIn");
        PlayerFreeze.Set(true);
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }

    void Hide()
    {
        if (panel != null) panel.SetActive(false);
        PlayerFreeze.Set(false);
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    void Choose(int i)
    {
        if (chosen) return;
        chosen = true;
        if (panel != null) panel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        PlayerFreeze.Set(false);
        endings.choices[i].Complete();
    }
}
