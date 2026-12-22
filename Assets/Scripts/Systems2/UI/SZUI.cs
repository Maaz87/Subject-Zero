using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds Canvas UI in the style of the existing menus: Liberation Sans, bold italic cyan titles,
/// translucent dark-teal panels and teal outline buttons that fill solid when selected.
/// </summary>
public static class SZUI
{
    public static readonly Color Accent = new Color(0f, 1f, 0.824f);                  // title cyan (main menu)
    public static readonly Color Teal = new Color(0.53f, 0.85f, 0.83f);                // borders, idle text
    public static readonly Color TealDim = new Color(0.53f, 0.85f, 0.83f, 0.35f);
    public static readonly Color DarkText = new Color(0.05f, 0.15f, 0.17f);
    public static readonly Color Panel = new Color(0.113f, 0.238f, 0.26f, 0.78f);      // settings card
    public static readonly Color PanelDeep = new Color(0.03f, 0.07f, 0.08f, 0.92f);
    public static readonly Color Highlight = new Color(0.064f, 0.302f, 0.328f, 1f);
    public static readonly Color Cream = new Color(1f, 0.957f, 0.839f);
    public static readonly Color Grey = new Color(0.706f, 0.706f, 0.706f);
    public static readonly Color Blood = new Color(0.80f, 0.11f, 0.11f);
    public static readonly Color Bronze = new Color(0.80f, 0.52f, 0.30f), Silver = new Color(0.78f, 0.80f, 0.82f), Gold = new Color(0.95f, 0.78f, 0.30f);

    static TMP_FontAsset font;
    public static TMP_FontAsset Font
    {
        get
        {
            if (font == null) font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (font == null) font = TMP_Settings.defaultFontAsset;
            return font;
        }
    }

    // ------------------------------------------------------------------ layout primitives

    public static Canvas MakeCanvas(string name, int order, Transform parent = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent != null) go.transform.SetParent(parent, false);
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        sc.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return c;
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot ?? anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Fill(Transform parent, string name, float inset = 0f)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    public static Image Img(Transform parent, string name, Color c, Vector2 anchor, Vector2 pos, Vector2 size, Sprite sprite = null, Vector2? pivot = null)
    {
        var rt = Rect(parent, name, anchor, pos, size, pivot);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        if (sprite != null) { img.sprite = sprite; if (sprite.border != Vector4.zero) img.type = Image.Type.Sliced; }
        return img;
    }

    public static Image FillImg(Transform parent, string name, Color c, float inset = 0f)
    {
        var rt = Fill(parent, name, inset);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string s, float size, Color c, Vector2 anchor, Vector2 pos, Vector2 box,
                                        TextAlignmentOptions align = TextAlignmentOptions.TopLeft, FontStyles style = FontStyles.Normal, Vector2? pivot = null)
    {
        var rt = Rect(parent, name, anchor, pos, box, pivot);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = Font;
        t.text = s;
        t.fontSize = size;
        t.color = c;
        t.fontStyle = style;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.raycastTarget = false;
        t.richText = true;
        return t;
    }

    /// <summary>The bold italic cyan title used by the main menu and settings ("SETTINGS").</summary>
    public static TextMeshProUGUI Title(Transform parent, string s, Vector2 anchor, Vector2 pos, float size = 72f)
    {
        var t = Text(parent, "Title", s, size, Accent, anchor, pos, new Vector2(1100, size * 1.3f), TextAlignmentOptions.Left, FontStyles.Bold | FontStyles.Italic);
        t.characterSpacing = 4f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    /// <summary>Translucent teal panel with the thin teal frame and corner brackets of the settings card.</summary>
    public static RectTransform Card(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color? fill = null)
    {
        var bg = Img(parent, name, fill ?? Panel, anchor, pos, size);
        var rt = bg.rectTransform;
        var frame = FillImg(rt, "Frame", new Color(Teal.r, Teal.g, Teal.b, 0.22f));
        frame.sprite = Outline(); frame.type = Image.Type.Sliced;
        Brackets(rt, 34f, 3f, Teal);
        return rt;
    }

    public static void Brackets(RectTransform r, float len, float thick, Color c)
    {
        for (int sx = 0; sx <= 1; sx++)
            for (int sy = 0; sy <= 1; sy++)
            {
                var a = new Vector2(sx, sy);
                Img(r, "BracketH", c, a, Vector2.zero, new Vector2(len, thick), null, a);
                Img(r, "BracketV", c, a, Vector2.zero, new Vector2(thick, len), null, a);
            }
    }

    public static Image Line(Transform parent, Vector2 anchor, Vector2 pos, float width, Color c)
        => Img(parent, "Rule", c, anchor, pos, new Vector2(width, 1.5f));

    // ------------------------------------------------------------------ buttons

    /// <summary>Teal outline button that fills solid with dark text when hovered or selected (keyboard/mouse).</summary>
    public static SZButton Button(Transform parent, string label, Action onClick, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize = 30f)
    {
        var rt = Rect(parent, "Btn_" + label, anchor, pos, size);
        var bg = rt.gameObject.AddComponent<Image>();
        bg.color = Color.white;
        bg.sprite = Solid();
        var outline = FillImg(rt, "Outline", Teal);
        outline.sprite = Outline(); outline.type = Image.Type.Sliced;
        var b = rt.gameObject.AddComponent<SZButton>();
        b.targetGraphic = bg;
        b.label = Text(rt, "Label", label, fontSize, Teal, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAlignmentOptions.Center, FontStyles.Italic);
        b.label.textWrappingMode = TextWrappingModes.NoWrap;
        b.onPress = onClick;
        b.Init();
        return b;
    }

    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        UnityEngine.Object.DontDestroyOnLoad(es);
    }

    public static void Select(Selectable s)
    {
        if (s == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(s.gameObject);
    }

    public static void ClearChildren(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
    }

    // ------------------------------------------------------------------ generated sprites

    static Sprite solid, outline, triangle, diamond, circle, check;

    public static Sprite Solid()
    {
        if (solid != null) return solid;
        var t = new Texture2D(4, 4); var px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = Color.white; t.SetPixels(px); t.Apply();
        return solid = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(1, 1, 1, 1));
    }

    /// <summary>2-pixel outline, 9-sliced.</summary>
    public static Sprite Outline()
    {
        if (outline != null) return outline;
        const int S = 16, T = 2;
        var t = new Texture2D(S, S) { filterMode = FilterMode.Point };
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                t.SetPixel(x, y, (x < T || y < T || x >= S - T || y >= S - T) ? Color.white : Color.clear);
        t.Apply();
        return outline = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
    }

    static Sprite Shape(Func<float, float, bool> inside, int S = 64)
    {
        var t = new Texture2D(S, S);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < 3; sy++) for (int sx = 0; sx < 3; sx++)
                        if (inside((x + (sx + 0.5f) / 3f) / S * 2f - 1f, (y + (sy + 0.5f) / 3f) / S * 2f - 1f)) hits++;
                t.SetPixel(x, y, new Color(1, 1, 1, hits / 9f));
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>Arrow pointing up (+y), for the player on the map.</summary>
    public static Sprite Arrow() => triangle != null ? triangle : (triangle = Shape((x, y) =>
    {
        float ax = Mathf.Abs(x);
        bool tri = y > -0.8f && y < 0.9f && ax < (0.9f - y) * 0.42f;
        bool notch = y < -0.25f && ax < (-0.25f - y) * 0.9f;
        return tri && !notch;
    }));

    public static Sprite Diamond() => diamond != null ? diamond : (diamond = Shape((x, y) => Mathf.Abs(x) + Mathf.Abs(y) < 0.9f));
    public static Sprite Circle() => circle != null ? circle : (circle = Shape((x, y) => x * x + y * y < 0.85f));
    public static Sprite Check() => check != null ? check : (check = Shape((x, y) =>
    {
        float d1 = Mathf.Abs((y + 0.1f) - (-(x + 0.35f))) / 1.41f;       // short stroke
        float d2 = Mathf.Abs((y + 0.45f) - ((x + 0.1f) * 1.25f)) / 1.6f;  // long stroke
        return (d1 < 0.13f && x > -0.75f && x < -0.05f) || (d2 < 0.13f && x > -0.15f && x < 0.75f);
    }));

    /// <summary>Background art for full-screen menus (copied from the settings scene into Resources).</summary>
    public static Sprite MenuBackground() => Resources.Load<Sprite>("SZ/UI/MenuBackground");
}

/// <summary>
/// The menu button: teal outline and text when idle; teal fill with dark text when hovered or selected.
/// Mouse hover selects it, so keyboard and mouse always agree on what is highlighted.
/// </summary>
public class SZButton : Selectable, IPointerClickHandler, ISubmitHandler, IPointerEnterHandler
{
    public TextMeshProUGUI label;
    public Action onPress;
    public bool toggled;        // "chosen" look for segment buttons

    public void Init()
    {
        transition = Transition.None;
        Refresh(false);
    }

    public override void OnPointerEnter(PointerEventData e) { base.OnPointerEnter(e); if (IsInteractable()) Select(); }
    public void OnPointerClick(PointerEventData e) { if (IsInteractable() && e.button == PointerEventData.InputButton.Left) onPress?.Invoke(); }
    public void OnSubmit(BaseEventData e) { if (IsInteractable()) onPress?.Invoke(); }

    public override void OnSelect(BaseEventData e) { base.OnSelect(e); Refresh(true); }
    public override void OnDeselect(BaseEventData e) { base.OnDeselect(e); Refresh(false); }

    public void SetToggled(bool on)
    {
        toggled = on;
        Refresh(EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject);
    }

    void Refresh(bool focused)
    {
        var bg = targetGraphic as Image;
        bool lit = focused || toggled;
        if (bg != null) bg.color = focused ? SZUI.Teal : (toggled ? new Color(SZUI.Teal.r, SZUI.Teal.g, SZUI.Teal.b, 0.45f) : new Color(0, 0, 0, 0.25f));
        if (label != null)
        {
            label.color = !IsInteractable() ? new Color(SZUI.Teal.r, SZUI.Teal.g, SZUI.Teal.b, 0.3f) : (lit ? SZUI.DarkText : SZUI.Teal);
            label.fontStyle = lit ? (FontStyles.Bold | FontStyles.Italic) : FontStyles.Italic;
        }
    }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant);
        if (label != null) Refresh(state == SelectionState.Selected || state == SelectionState.Highlighted);
    }
}

/// <summary>Plays the UI Animator clips (Resources/SZ/Anim). Without the controller it just shows the element.</summary>
public static class SZAnim
{
    public static void Play(GameObject go, string controller, string trigger = "Show")
    {
        var anim = go.GetComponent<Animator>();
        if (anim == null)
        {
            var ctrl = Resources.Load<RuntimeAnimatorController>("SZ/Anim/" + controller);
            if (ctrl == null) { var cg = go.GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = 1f; return; }
            anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        }
        anim.ResetTrigger(trigger);
        anim.SetTrigger(trigger);
    }
}
