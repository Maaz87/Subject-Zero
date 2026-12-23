using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The new HUD layer (beside the existing HUDPanel): objective banner and line, the "In hand" card,
/// pickup and trophy toasts, and the save indicator. Show/hide fades are Animation clips (Resources/SZ/Anim).
/// </summary>
public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }

    Canvas canvas;
    CanvasGroup root;
    // objective
    RectTransform banner; TextMeshProUGUI bannerKicker, bannerTitle, bannerChapter;
    TextMeshProUGUI objectiveLine;
    // in hand
    RectTransform handCard; Image handIcon; TextMeshProUGUI handName, handCount, handHint, handSlots;
    Image chargeBar, chargeBack;
    // toasts
    readonly Queue<(Sprite, string, string)> toastQueue = new Queue<(Sprite, string, string)>();
    RectTransform toast; Image toastIcon; TextMeshProUGUI toastKicker, toastName; float toastBusy;
    RectTransform trophy; Image trophyIcon; TextMeshProUGUI trophyName; readonly Queue<TrophyDef> trophyQueue = new Queue<TrophyDef>(); float trophyBusy;
    RectTransform saved;
    RectTransform place; TextMeshProUGUI placeName, placeSub; float placeDelay = -1f;

    float poll;
    string lastHand;

    void Awake()
    {
        Instance = this;
        canvas = SZUI.MakeCanvas("SZ HUD", 40, transform);
        root = canvas.gameObject.AddComponent<CanvasGroup>();
        root.interactable = false; root.blocksRaycasts = false;
        Build();
        ObjectiveTracker.Changed += OnObjective;
        HeldItem.Picked += OnPicked;
        Trophies.Unlocked += t => trophyQueue.Enqueue(t);
        MarbleCollectible.Taken += (m, n) => Toast(Items.Icon("marble_" + Marbles.Colour(m.number)), "LOST MARBLE  " + n + "/" + Marbles.Total, "A glass marble");
        SaveSystem.Saved += slot => { if (saved != null) SZAnim.Play(saved.gameObject, "SZToast"); };
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (sc, mode) => { if (mode == UnityEngine.SceneManagement.LoadSceneMode.Single) placeDelay = 1.4f; };
    }

    void OnDestroy()
    {
        ObjectiveTracker.Changed -= OnObjective;
        HeldItem.Picked -= OnPicked;
    }

    // ------------------------------------------------------------------ build

    void Build()
    {
        var c = canvas.transform;

        // objective banner, top left
        banner = SZUI.Rect(c, "ObjectiveBanner", new Vector2(0, 1), new Vector2(48, -44), new Vector2(760, 130));
        var bcg = banner.gameObject.AddComponent<CanvasGroup>(); bcg.alpha = 0f;
        SZUI.Img(banner, "Bar", SZUI.Accent, new Vector2(0, 1), new Vector2(0, -6), new Vector2(4, 110));
        bannerKicker = SZUI.Text(banner, "Kicker", "NEW OBJECTIVE", 20, SZUI.Teal, new Vector2(0, 1), new Vector2(22, -4), new Vector2(720, 28), TextAlignmentOptions.TopLeft, FontStyles.Bold);
        bannerKicker.characterSpacing = 6f;
        bannerTitle = SZUI.Text(banner, "Title", "", 38, SZUI.Cream, new Vector2(0, 1), new Vector2(22, -32), new Vector2(720, 52), TextAlignmentOptions.TopLeft, FontStyles.Italic);
        bannerChapter = SZUI.Text(banner, "Chapter", "", 20, SZUI.Grey, new Vector2(0, 1), new Vector2(22, -84), new Vector2(720, 28), TextAlignmentOptions.TopLeft, FontStyles.Italic);

        objectiveLine = SZUI.Text(c, "ObjectiveLine", "", 22, new Color(SZUI.Cream.r, SZUI.Cream.g, SZUI.Cream.b, 0.6f), new Vector2(0, 1), new Vector2(70, -48), new Vector2(700, 32), TextAlignmentOptions.TopLeft, FontStyles.Italic);

        // in hand, bottom right
        handCard = SZUI.Rect(c, "InHand", new Vector2(1, 0), new Vector2(-40, 40), new Vector2(430, 150));
        SZUI.FillImg(handCard, "Back", new Color(0.02f, 0.05f, 0.06f, 0.62f));
        var fr = SZUI.FillImg(handCard, "Frame", SZUI.TealDim); fr.sprite = SZUI.Outline(); fr.type = Image.Type.Sliced;
        SZUI.Brackets(handCard, 18f, 2f, SZUI.Teal);
        SZUI.Text(handCard, "Kicker", "IN HAND", 16, SZUI.Teal, new Vector2(0, 1), new Vector2(150, -14), new Vector2(260, 22), TextAlignmentOptions.TopLeft, FontStyles.Bold).characterSpacing = 6f;
        handIcon = SZUI.Img(handCard, "Icon", Color.white, new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(122, 122), null, new Vector2(0, 0.5f));
        handIcon.preserveAspect = true;
        handName = SZUI.Text(handCard, "Name", "", 28, SZUI.Cream, new Vector2(0, 1), new Vector2(150, -38), new Vector2(230, 38), TextAlignmentOptions.TopLeft, FontStyles.Italic);
        handName.textWrappingMode = TextWrappingModes.NoWrap;
        handCount = SZUI.Text(handCard, "Count", "", 26, SZUI.Accent, new Vector2(1, 1), new Vector2(-16, -38), new Vector2(80, 38), TextAlignmentOptions.TopRight, FontStyles.Bold);
        handHint = SZUI.Text(handCard, "Hint", "", 17, SZUI.Grey, new Vector2(0, 1), new Vector2(150, -78), new Vector2(266, 44), TextAlignmentOptions.TopLeft);
        chargeBack = SZUI.Img(handCard, "ChargeBack", new Color(1, 1, 1, 0.12f), new Vector2(0, 0), new Vector2(150, 18), new Vector2(260, 6), null, new Vector2(0, 0));
        chargeBar = SZUI.Img(handCard, "Charge", SZUI.Teal, new Vector2(0, 0), new Vector2(150, 18), new Vector2(260, 6), null, new Vector2(0, 0));
        handSlots = SZUI.Text(c, "Slots", "", 16, new Color(SZUI.Teal.r, SZUI.Teal.g, SZUI.Teal.b, 0.8f), new Vector2(1, 0), new Vector2(-40, 196), new Vector2(430, 24), TextAlignmentOptions.BottomRight);

        // pickup toast, right middle
        toast = SZUI.Rect(c, "PickupToast", new Vector2(1, 0.5f), new Vector2(-40, -40), new Vector2(460, 96));
        toast.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
        SZUI.FillImg(toast, "Back", new Color(0.02f, 0.05f, 0.06f, 0.72f));
        SZUI.Img(toast, "Bar", SZUI.Accent, new Vector2(0, 0.5f), Vector2.zero, new Vector2(4, 96), null, new Vector2(0, 0.5f));
        toastIcon = SZUI.Img(toast, "Icon", Color.white, new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(80, 80), null, new Vector2(0, 0.5f));
        toastIcon.preserveAspect = true;
        toastKicker = SZUI.Text(toast, "Kicker", "PICKED UP", 16, SZUI.Teal, new Vector2(0, 1), new Vector2(108, -14), new Vector2(340, 22), TextAlignmentOptions.TopLeft, FontStyles.Bold);
        toastKicker.characterSpacing = 6f;
        toastName = SZUI.Text(toast, "Name", "", 28, SZUI.Cream, new Vector2(0, 1), new Vector2(108, -40), new Vector2(340, 40), TextAlignmentOptions.TopLeft, FontStyles.Italic);

        // trophy popup, top right
        trophy = SZUI.Rect(c, "TrophyToast", new Vector2(1, 1), new Vector2(-40, -130), new Vector2(480, 110));
        trophy.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
        SZUI.FillImg(trophy, "Back", new Color(0.02f, 0.05f, 0.06f, 0.8f));
        var tf = SZUI.FillImg(trophy, "Frame", SZUI.TealDim); tf.sprite = SZUI.Outline(); tf.type = Image.Type.Sliced;
        trophyIcon = SZUI.Img(trophy, "Medal", Color.white, new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(92, 92), null, new Vector2(0, 0.5f));
        trophyIcon.preserveAspect = true;
        var tk = SZUI.Text(trophy, "Kicker", "TROPHY EARNED", 16, SZUI.Teal, new Vector2(0, 1), new Vector2(118, -16), new Vector2(350, 22), TextAlignmentOptions.TopLeft, FontStyles.Bold);
        tk.characterSpacing = 6f;
        trophyName = SZUI.Text(trophy, "Name", "", 28, SZUI.Cream, new Vector2(0, 1), new Vector2(118, -42), new Vector2(350, 60), TextAlignmentOptions.TopLeft, FontStyles.Italic);

        // location card, lower centre: shown when you arrive in a wing
        place = SZUI.Rect(c, "Location", new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(1000, 120), new Vector2(0.5f, 0.5f));
        place.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
        placeName = SZUI.Text(place, "Name", "", 64, SZUI.Accent, new Vector2(0.5f, 1), Vector2.zero, new Vector2(1000, 76), TextAlignmentOptions.Top, FontStyles.Bold | FontStyles.Italic, new Vector2(0.5f, 1));
        placeName.characterSpacing = 10f;
        SZUI.Img(place, "Rule", SZUI.TealDim, new Vector2(0.5f, 0.5f), new Vector2(0, -22), new Vector2(420, 1.5f), null, new Vector2(0.5f, 0.5f));
        placeSub = SZUI.Text(place, "Sub", "", 24, SZUI.Cream, new Vector2(0.5f, 0), Vector2.zero, new Vector2(1000, 34), TextAlignmentOptions.Bottom, FontStyles.Italic, new Vector2(0.5f, 0));

        // save indicator, bottom left above the battery bar
        saved = SZUI.Rect(c, "Saved", new Vector2(0, 0), new Vector2(40, 150), new Vector2(260, 34));
        saved.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
        SZUI.Img(saved, "Dot", SZUI.Accent, new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(14, 14), SZUI.Diamond(), new Vector2(0, 0.5f));
        SZUI.Text(saved, "Text", "PROGRESS SAVED", 18, SZUI.Teal, new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(240, 30), TextAlignmentOptions.Left, FontStyles.Bold | FontStyles.Italic, new Vector2(0, 0.5f)).characterSpacing = 4f;
    }

    // ------------------------------------------------------------------ events

    // Objectives are not announced on their own. One shows when the player asks (J), when they come near the thing
    // it needs while it is still not done, or when they have been on it for StuckAfter seconds (then again every StuckAfter).
    public const float StuckAfter = 120f, NearDistance = 4f, LineSeconds = 8f;
    float lineUntil, lastStuckReveal = -999f, nearPoll; Transform player; int nearShownFor = -1, stuckFor = -1;

    void OnObjective(Objective o, bool completedPrevious)
    {
        // a change is not announced; it is revealed later if the player needs it
    }

    void Reveal(Objective o, bool completedPrevious)
    {
        if (o == null || banner == null) return;
        lineUntil = GameSession.PlayTime + LineSeconds;
        var w = WorldState.Capture();
        bannerKicker.text = completedPrevious ? "OBJECTIVE COMPLETE  //  NEW OBJECTIVE" : "OBJECTIVE";
        bannerTitle.text = o.Title(w);
        bannerChapter.text = o.chapter;
        SZAnim.Play(banner.gameObject, "SZBanner");
    }

    /// <summary>Shows the current objective again (J key).</summary>
    public void ShowObjective()
    {
        var t = ObjectiveTracker.Instance;
        if (t != null && t.Current != null) Reveal(t.Current, false);
    }

    void OnPicked(ItemDef item) => Toast(Items.Icon(item.icon), "PICKED UP", item.name);

    public void Toast(Sprite icon, string kicker, string name) => toastQueue.Enqueue((icon, kicker, name));

    // ------------------------------------------------------------------ update

    void Update()
    {
        bool gameplay = GameSession.InGameplay;
        bool uiOpen = PlayerState.UIOpen || Time.timeScale == 0f;
        root.alpha = gameplay && !uiOpen ? 1f : 0f;
        if (!gameplay) return;

        var w = WorldState.Capture();
        var held = HeldItem.Refresh(w);
        Trophies.Check(w);
        UpdateHand(w, held);

        // objective line (option), hidden while the banner shows the same thing
        var cur = ObjectiveTracker.Instance != null ? ObjectiveTracker.Instance.Current : null;
        var bcg = banner.GetComponent<CanvasGroup>();
        var tr = ObjectiveTracker.Instance;
        if (cur != null && tr != null)
        {
            // stuck: nothing done for a while
            if (stuckFor != tr.CurrentIndex) { stuckFor = tr.CurrentIndex; lastStuckReveal = GameSession.PlayTime; }
            if (tr.SinceChange > StuckAfter && GameSession.PlayTime - lastStuckReveal > StuckAfter) { lastStuckReveal = GameSession.PlayTime; Reveal(cur, false); }
            // near the thing the objective needs, still not done: once per objective
            nearPoll -= Time.unscaledDeltaTime;
            if (nearShownFor != tr.CurrentIndex && nearPoll <= 0f)
            {
                nearPoll = 0.5f;
                if (player == null) { var pm = FindFirstObjectByType<PlayerMove>(); if (pm != null) player = pm.transform; }
                var mk = ObjectiveTracker.MarkerInScene(); var pl = player;
                if (mk != null && pl != null && Vector3.Distance(mk.position, pl.position) < NearDistance) { nearShownFor = tr.CurrentIndex; Reveal(cur, false); }
            }
        }
        bool showLine = SubjectZeroSettings.ObjectiveOnHud && cur != null && GameSession.PlayTime < lineUntil;
        objectiveLine.text = showLine ? "<color=#00FFD2>//</color>  " + cur.Title(w) : "";
        objectiveLine.alpha = bcg.alpha > 0.05f ? 0f : 1f;

        // input: J objective, wheel / 1-4 in-hand item
        var kb = Keyboard.current; var mouse = Mouse.current;
        if (!uiOpen && kb != null)
        {
            if (kb.jKey.wasPressedThisFrame && !(GameMenu.Instance != null && GameMenu.Instance.IsOpen)) ShowObjective();
            if (kb.hKey.wasPressedThisFrame && !CodeOpen() && Items.Carried(w).Count > 0) HeldItem.ToggleEmpty();
            for (int i = 0; i < 4; i++)
                if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame && !CodeOpen()) HeldItem.Pick(w, i);
        }
        if (!uiOpen && mouse != null && !PlayerState.IsHidden)
        {
            float s = mouse.scroll.ReadValue().y;
            if (s > 0.1f) HeldItem.Cycle(w, -1); else if (s < -0.1f) HeldItem.Cycle(w, 1);
        }

        // location card shortly after arriving
        if (placeDelay > 0f)
        {
            placeDelay -= Time.unscaledDeltaTime;
            if (placeDelay <= 0f)
            {
                string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                placeName.text = GameSession.WingName(scene).ToUpper();
                var ob = ObjectiveTracker.Instance != null ? ObjectiveTracker.Instance.Current : null;
                placeSub.text = ob != null ? ob.chapter : "";
                SZAnim.Play(place.gameObject, "SZBanner");
            }
        }

        // toasts one after another (each clip lasts about 3.7 s)
        toastBusy -= Time.unscaledDeltaTime;
        if (toastBusy <= 0f && toastQueue.Count > 0)
        {
            var (icon, kicker, name) = toastQueue.Dequeue();
            toastIcon.sprite = icon; toastIcon.enabled = icon != null;
            toastKicker.text = kicker; toastName.text = name;
            SZAnim.Play(toast.gameObject, "SZToast");
            toastBusy = toastQueue.Count > 0 ? 1.6f : 3.7f;
        }
        trophyBusy -= Time.unscaledDeltaTime;
        if (trophyBusy <= 0f && trophyQueue.Count > 0)
        {
            var t = trophyQueue.Dequeue();
            trophyIcon.sprite = Items.Icon("medal_" + t.tier.ToString().ToLower());
            trophyName.text = t.name;
            SZAnim.Play(trophy.gameObject, "SZToast");
            trophyBusy = 4f;
        }
    }

    static bool CodeOpen() => CodePanel.Instance != null && CodePanel.Instance.IsOpen;

    void UpdateHand(WorldState w, ItemDef held)
    {
        var carried = Items.Carried(w);
        handSlots.text = "";
        if (held == null && HeldItem.EmptyHands && carried.Count > 0)
        {
            // hands free: the card stays, empty, so the player knows where the items went
            handCard.gameObject.SetActive(true);
            if (lastHand != "") { lastHand = ""; handIcon.sprite = null; handIcon.enabled = false; }
            handName.text = "Hands free"; handCount.text = "";
            handHint.text = "[H] or the wheel to take an item out";
            chargeBar.gameObject.SetActive(false); chargeBack.gameObject.SetActive(false);
            return;
        }
        handCard.gameObject.SetActive(held != null);
        if (held == null) return;
        if (held.id != lastHand) { lastHand = held.id; handIcon.sprite = Items.Icon(held.icon); handIcon.enabled = handIcon.sprite != null; }
        handName.text = held.name;
        int count = held.count(w);
        handCount.text = count > 1 ? "x" + count : "";
        handHint.text = held.useHint;
        bool torch = held.id == "flashlight";
        chargeBar.gameObject.SetActive(torch); chargeBack.gameObject.SetActive(torch);
        if (torch)
        {
            chargeBar.rectTransform.sizeDelta = new Vector2(260f * Mathf.Clamp01(w.charge / 100f), 6f);
            chargeBar.color = w.charge < 25f ? SZUI.Blood : SZUI.Teal;
        }
        if (carried.Count > 1)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < carried.Count; i++)
            {
                bool sel = carried[i].Key.id == held.id;
                sb.Append(sel ? "<color=#00FFD2>" : "").Append(i < 4 ? (i + 1) + " " : "").Append(carried[i].Key.name).Append(sel ? "</color>" : "");
                if (i < carried.Count - 1) sb.Append("   ");
            }
            handSlots.text = sb + "   <color=#8a9a9a>[Wheel]</color>";
        }
    }
}
