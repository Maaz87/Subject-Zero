using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// SUBJECT ZERO - SETTINGS scene (horror look). Separate from the main menu script.
/// Attach to an EMPTY GameObject in a scene named "Settings".
/// BACK / Esc saves and returns to "Main Menu Scene". DEFAULTS resets everything.
/// The saved-values class SubjectZeroSettings is at the bottom of this file.
/// </summary>
public class SubjectZeroSettingsMenu : MonoBehaviour
{
    [Header("Scenes")]
    public string mainMenuScene = "MainMenu";

    [Header("Fonts (optional, otherwise OS serif/mono is used)")]
    public TMP_FontAsset serifFont;
    public TMP_FontAsset monoFont;
    public Font serifSource;
    public Font monoSource;
    public TMP_FontAsset titleFont;

    [Header("Colors")]
    public Color teal = new Color(0.53f, 0.85f, 0.83f);
    public Color idle = new Color(0.90f, 0.92f, 0.91f);
    public Color grey = new Color(0.68f, 0.72f, 0.72f);
    public Color blood = new Color(0.80f, 0.11f, 0.11f);
    public bool alwaysShowBorders = true;

    [Header("Text")]
    public string topLine = "PATIENT NO. 14";
    public string footerRight = "HOLLOWMERE RESEARCH ANNEX";

    [Header("Audio (optional)")]
    public AudioClip hoverClip;
    public AudioClip clickClip;

    const float RefW = 1920f, RefH = 1080f;
    const float GlowPad = 20f;
    const float ColL = 436f, ColR = 1486f;     // content column (1920x1080 reference space)
    static readonly Color RuleColor = new Color(0.14f, 0.21f, 0.22f, 1f);
    static readonly Color LabelCol = new Color(0.95f, 0.96f, 0.95f);
    static readonly Color SubCol = new Color(0.68f, 0.72f, 0.72f);
    static readonly Color Bright = new Color(0.62f, 0.96f, 0.94f);

    CanvasGroup fade, cardGroup;
    Transform cardT;
    MenuItem backItem, defaultsItem;
    Selectable firstSetting;
    RawImage scanlines, grain;
    Image vignette, ceiling, recDot;
    TMP_Text titleText, titleGhost, recText;
    Material titleMat;
    RectTransform fog1, fog2;
    RectTransform[] rowRoots = new RectTransform[6];
    CanvasGroup[] rowGroups = new CanvasGroup[6];
    Image[] bands = new Image[5], bars = new Image[5];
    TMP_Text[] rowLabels = new TMP_Text[5];
    Selectable[][] rowSel = new Selectable[5][];
    float[] rowFocus = new float[5];
    SegmentButton[] gfxSegs, diffSegs, subSegs;
    CancelSlider masterSlider, musicSlider;
    RectTransform[] dust; Image[] dustImg; float[] dustSpeed, dustPhase, dustDrift;
    AudioSource sfx;
    float flick = 1f, grainTimer;
    int lastSec = -1;
    bool loading;

    // ================================================================ setup
    void Awake()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        SubjectZeroSettings.ApplyAll();

        EnsureEventSystem();
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        BuildUI();
    }

    void Start()
    {
        StartCoroutine(Intro());
        StartCoroutine(FlickerLoop());
        StartCoroutine(GlitchLoop());
    }

    static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    // ================================================================ UI build
    void BuildUI()
    {
        var serif = BuildFont(serifFont, serifSource, "Georgia", "Times New Roman", "Liberation Serif");
        var mono = BuildFont(monoFont, monoSource, "Courier New", "Consolas", "Liberation Mono");
        var titleF = titleFont != null ? titleFont : serif;

        var cgo = new GameObject("SettingsCanvas", typeof(RectTransform));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(RefW, RefH);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();
        var root = (RectTransform)cgo.transform;

        // ---- atmosphere: dark room, flickering ceiling light, drifting fog
        var bg = MakeRect(root, "Background", Stretch, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.034f), true);
        StretchFull(bg.rectTransform);

        ceiling = MakeRect(root, "CeilingLight", TopCenter, new Vector2(0, -420), new Vector2(1900, 1500), new Color(0.30f, 0.62f, 0.62f, 0.16f));
        ceiling.sprite = RadialSprite(false);

        var f1 = MakeRect(root, "Fog1", TopCenter, new Vector2(-300, -700), new Vector2(2200, 900), new Color(0.35f, 0.60f, 0.60f, 0.06f));
        f1.sprite = RadialSprite(false); fog1 = f1.rectTransform;
        var f2 = MakeRect(root, "Fog2", TopCenter, new Vector2(400, -450), new Vector2(2000, 800), new Color(0.50f, 0.20f, 0.20f, 0.04f));
        f2.sprite = RadialSprite(false); fog2 = f2.rectTransform;

        // ---- card (case-file panel with corner brackets)
        var cardGo = new GameObject("Card", typeof(RectTransform), typeof(CanvasGroup));
        cardGo.transform.SetParent(root, false);
        StretchFull((RectTransform)cardGo.transform);
        cardGroup = cardGo.GetComponent<CanvasGroup>();
        cardT = cardGo.transform;
        MakeRect(cardT, "Frame", TopCenter, new Vector2(1, -535), new Vector2(1134, 994), new Color(0.12f, 0.20f, 0.21f));
        MakeRect(cardT, "Panel", TopCenter, new Vector2(1, -535), new Vector2(1130, 990), new Color(0.034f, 0.048f, 0.054f));
        Brackets(cardT, 1f, 535f, 1148f, 1008f, teal);

        BuildHeader(serif, titleF, mono);
        BuildSettings(root, serif, mono);

        // ---- floating dust over everything in the card
        BuildDust(root);

        // ---- footer
        var fl = MakeText(root, "FooterL", "SUBJECT ZERO  //  CONFIG", 17, new Color(0.60f, 0.64f, 0.64f), FontStyles.Normal, mono,
                          BottomLeft, new Vector2(32, 26), new Vector2(600, 28), 2f);
        fl.alignment = TextAlignmentOptions.BottomLeft;
        var fr = MakeText(root, "FooterR", footerRight, 17, new Color(0.60f, 0.64f, 0.64f), FontStyles.Normal, mono,
                          BottomRight, new Vector2(-32, 26), new Vector2(700, 28), 2f);
        fr.alignment = TextAlignmentOptions.BottomRight;

        // ---- screen effects (never block clicks)
        vignette = MakeRect(root, "Vignette", Stretch, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.5f));
        StretchFull(vignette.rectTransform);
        vignette.sprite = RadialSprite(true);

        var slGo = new GameObject("Scanlines", typeof(RectTransform), typeof(RawImage));
        slGo.transform.SetParent(root, false);
        StretchFull((RectTransform)slGo.transform);
        scanlines = slGo.GetComponent<RawImage>();
        scanlines.raycastTarget = false;
        var tex = new Texture2D(1, 3, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        tex.SetPixel(0, 0, new Color(0, 0, 0, 0.05f));
        tex.SetPixel(0, 1, Color.clear);
        tex.SetPixel(0, 2, Color.clear);
        tex.Apply();
        scanlines.texture = tex;
        scanlines.uvRect = new Rect(0, 0, 1, RefH / 3f);

        var gGo = new GameObject("Grain", typeof(RectTransform), typeof(RawImage));
        gGo.transform.SetParent(root, false);
        StretchFull((RectTransform)gGo.transform);
        grain = gGo.GetComponent<RawImage>();
        grain.raycastTarget = false;
        var gtex = new Texture2D(96, 96, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        for (int y = 0; y < 96; y++)
            for (int x = 0; x < 96; x++)
            {
                float v = UnityEngine.Random.value;
                gtex.SetPixel(x, y, new Color(v, v, v, 1f));
            }
        gtex.Apply();
        grain.texture = gtex;
        grain.color = new Color(1, 1, 1, 0.05f);
        grain.uvRect = new Rect(0, 0, RefW / 96f, RefH / 96f);

        var fadeImg = MakeRect(root, "Fade", Stretch, Vector2.zero, Vector2.zero, Color.black);
        StretchFull(fadeImg.rectTransform);
        fade = fadeImg.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 1f; fade.blocksRaycasts = false; fade.interactable = false;
    }

    void BuildHeader(TMP_FontAsset serif, TMP_FontAsset titleF, TMP_FontAsset mono)
    {
        var c = cardT;
        LeftText(c, "Top", topLine, 26, grey, FontStyles.Italic, serif, 96f, 5f);

        titleGhost = LeftText(c, "TitleGhost", "SETTINGS", 84, blood, FontStyles.Bold, titleF, 158f, 2f);
        titleGhost.alpha = 0f;
        titleText = LeftText(c, "Head", "SETTINGS", 84, teal, FontStyles.Bold, titleF, 158f, 2f);
        titleMat = titleText.fontMaterial;
        titleMat.EnableKeyword(ShaderUtilities.Keyword_Glow);
        titleMat.SetFloat(ShaderUtilities.ID_GlowOffset, 0f);
        titleMat.SetFloat(ShaderUtilities.ID_GlowInner, 0.1f);
        titleMat.SetFloat(ShaderUtilities.ID_GlowOuter, 0.55f);
        titleMat.SetFloat(ShaderUtilities.ID_GlowPower, 0.6f);
        titleText.UpdateMeshPadding();

        MakeRect(c, "TitleRule", TopCenter, new Vector2((ColL + ColR) / 2f - 960f, -222f), new Vector2(ColR - ColL, 1f),
                 new Color(0.31f, 0.65f, 0.65f, 0.35f));
        MakeRect(c, "TitleRuleBright", TopCenter, new Vector2(ColL - 960f + 70f, -222f), new Vector2(140f, 3f), teal);

        recDot = MakeRect(c, "RecDot", TopCenter, new Vector2(ColR - 960f - 188f, -96f), new Vector2(16f, 16f), blood);
        recDot.sprite = RadialSprite(false);
        recText = MakeText(c, "Rec", "REC  00:00:00", 20, new Color(0.78f, 0.80f, 0.80f), FontStyles.Normal, mono,
                           TopCenter, new Vector2(ColR - 960f - 80f, -96f), new Vector2(170f, 30f), 2f);
        recText.alignment = TextAlignmentOptions.Right;
    }

    void Brackets(Transform p, float cx, float cy, float w, float h, Color c)
    {
        const float L = 52f, T = 3f;
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            {
                float x = cx + sx * w / 2f, yEdge = cy + sy * h / 2f;
                MakeRect(p, "BH", TopCenter, new Vector2(x - sx * L / 2f, -yEdge), new Vector2(L, T), c);
                MakeRect(p, "BV", TopCenter, new Vector2(x, -(yEdge - sy * L / 2f)), new Vector2(T, L), c);
            }
    }

    void BuildDust(RectTransform root)
    {
        const int N = 42;
        dust = new RectTransform[N]; dustImg = new Image[N];
        dustSpeed = new float[N]; dustPhase = new float[N]; dustDrift = new float[N];
        var spr = RadialSprite(false);
        for (int i = 0; i < N; i++)
        {
            float s = UnityEngine.Random.Range(4f, 10f);
            var im = MakeRect(root, "Dust" + i, TopCenter,
                              new Vector2(UnityEngine.Random.Range(-960f, 960f), -UnityEngine.Random.Range(0f, 1080f)),
                              new Vector2(s, s), new Color(0.7f, 0.95f, 0.93f, 0.2f));
            im.sprite = spr;
            dustImg[i] = im; dust[i] = im.rectTransform;
            dustSpeed[i] = UnityEngine.Random.Range(6f, 22f);
            dustPhase[i] = UnityEngine.Random.Range(0f, 6.28f);
            dustDrift[i] = UnityEngine.Random.Range(6f, 18f);
        }
    }

    // ================================================================ settings rows
    void BuildSettings(RectTransform root, TMP_FontAsset serif, TMP_FontAsset mono)
    {
        for (int i = 0; i < rowRoots.Length; i++)
        {
            var go = new GameObject("Row" + i, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(root, false);
            StretchFull((RectTransform)go.transform);
            rowRoots[i] = (RectTransform)go.transform;
            rowGroups[i] = go.GetComponent<CanvasGroup>();
        }

        float[] ys = { 281f, 404f, 528f, 654f, 781f };
        string[] names = { "Graphics preset", "Difficulty", "Subtitles", "Master volume", "Music volume" };
        string[] subs = { "Low runs on a low-end laptop.", "Changes encounters and resources, never the story.", "Shown for all audio.", null, null };
        for (int i = 0; i < 5; i++)
        {
            var rp = rowRoots[i];
            bool hasSub = subs[i] != null;
            bands[i] = MakeRect(rp, "Band", TopCenter, new Vector2(1f, -ys[i]), new Vector2(ColR - ColL + 50f, 100f),
                                new Color(teal.r, teal.g, teal.b, 0f));
            bars[i] = MakeRect(rp, "Bar", TopCenter, new Vector2(ColL - 960f - 22f, -ys[i]), new Vector2(4f, 76f),
                               new Color(teal.r, teal.g, teal.b, 0f));
            rowLabels[i] = LeftText(rp, "Label" + i, names[i], 30, LabelCol, FontStyles.Normal, serif, ys[i] - (hasSub ? 14f : 0f), 0.5f);
            if (hasSub) LeftText(rp, "Sub" + i, subs[i], 20, SubCol, FontStyles.Italic, serif, ys[i] + 20f, 0.3f);
            MakeRect(rp, "Rule" + i, TopCenter, new Vector2((ColL + ColR) / 2f - 960f, -(ys[i] + 62f)),
                     new Vector2(ColR - ColL, 1f), RuleColor);
        }

        gfxSegs = MakeSegments(rowRoots[0], ys[0], new[] { "LOW", "MEDIUM", "HIGH" }, SubjectZeroSettings.Graphics, serif,
                               v => SubjectZeroSettings.Graphics = v);
        diffSegs = MakeSegments(rowRoots[1], ys[1], new[] { "EASY", "NORMAL", "HARD" }, SubjectZeroSettings.Difficulty, serif,
                                v => SubjectZeroSettings.Difficulty = v);
        subSegs = MakeSegments(rowRoots[2], ys[2], new[] { "ON", "OFF" }, SubjectZeroSettings.Subtitles ? 0 : 1, serif,
                               v => SubjectZeroSettings.Subtitles = (v == 0));
        masterSlider = MakeSlider(rowRoots[3], ys[3], SubjectZeroSettings.Master, mono, v => SubjectZeroSettings.Master = v);
        musicSlider = MakeSlider(rowRoots[4], ys[4], SubjectZeroSettings.Music, mono, v => SubjectZeroSettings.Music = v);

        rowSel[0] = ToSel(gfxSegs); rowSel[1] = ToSel(diffSegs); rowSel[2] = ToSel(subSegs);
        rowSel[3] = new Selectable[] { masterSlider }; rowSel[4] = new Selectable[] { musicSlider };
        firstSetting = gfxSegs[0];

        // ---- BACK (left) and DEFAULTS (right)
        backItem = MakeItem(rowRoots[5], "BACK", 910f, serif, GoBack);
        var br = (RectTransform)backItem.transform;
        br.sizeDelta = new Vector2(200f, 66f);
        br.anchoredPosition = new Vector2(ColL - 960f + 76f, -910f);
        backItem.label.alignment = TextAlignmentOptions.Left;
        backItem.label.rectTransform.offsetMin = new Vector2(24f, 0f);
        backItem.border.rectTransform.sizeDelta = new Vector2(200f + 2f * GlowPad, 58f + 2f * GlowPad);
        backItem.onCancel = GoBack;

        defaultsItem = MakeItem(rowRoots[5], "DEFAULTS", 910f, serif, ResetDefaults);
        var dr = (RectTransform)defaultsItem.transform;
        dr.sizeDelta = new Vector2(220f, 66f);
        dr.anchoredPosition = new Vector2(ColR - 960f - 86f, -910f);
        defaultsItem.label.alignment = TextAlignmentOptions.Right;
        defaultsItem.label.rectTransform.offsetMax = new Vector2(-24f, 0f);
        defaultsItem.border.rectTransform.sizeDelta = new Vector2(220f + 2f * GlowPad, 58f + 2f * GlowPad);
        defaultsItem.onCancel = GoBack;

        var n1 = backItem.navigation; n1.mode = Navigation.Mode.Automatic; backItem.navigation = n1;
        var n2 = defaultsItem.navigation; n2.mode = Navigation.Mode.Automatic; defaultsItem.navigation = n2;
    }

    static Selectable[] ToSel(SegmentButton[] a)
    {
        var r = new Selectable[a.Length];
        for (int i = 0; i < a.Length; i++) r[i] = a[i];
        return r;
    }

    static TMP_Text LeftText(Transform p, string name, string s, float size, Color c, FontStyles st,
                             TMP_FontAsset f, float yFromTop, float spacing)
    {
        const float w = 800f;
        var t = MakeText(p, name, s, size, c, st, f, TopCenter,
                         new Vector2(ColL - 960f + w / 2f, -yFromTop), new Vector2(w, 60f), spacing);
        t.alignment = TextAlignmentOptions.Left;
        return t;
    }

    /// <summary>Right-aligned segmented control (LOW | MEDIUM | HIGH).</summary>
    SegmentButton[] MakeSegments(Transform p, float y, string[] labels, int selected, TMP_FontAsset font, Action<int> onChange)
    {
        const float W = 148f, H = 68f;
        int n = labels.Length;
        float w = n * W + (n + 1);
        var box = MakeRect(p, "Segments", TopCenter, new Vector2(ColR - w / 2f - 960f, -y),
                           new Vector2(w, H + 2f), new Color(0.24f, 0.33f, 0.35f));
        var segs = new SegmentButton[n];
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("Seg_" + labels[i], typeof(RectTransform), typeof(Image));
            go.transform.SetParent(box.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(1f + i * (W + 1f), 0f);
            rt.sizeDelta = new Vector2(W, H);

            var bgImg = go.GetComponent<Image>();
            bgImg.raycastTarget = true;

            var seg = go.AddComponent<SegmentButton>();
            seg.targetGraphic = bgImg;
            seg.bg = bgImg;
            seg.owner = this;
            seg.teal = teal;

            var lbl = MakeText(go.transform, "Label", labels[i], 26, idle, FontStyles.Normal, font,
                               Stretch, Vector2.zero, Vector2.zero, 2f);
            StretchFull(lbl.rectTransform);
            seg.label = lbl;

            var ul = MakeRect(go.transform, "Underline", Stretch, Vector2.zero, Vector2.zero, teal);
            var ur = ul.rectTransform;
            ur.anchorMin = Vector2.zero; ur.anchorMax = new Vector2(1f, 0f); ur.pivot = new Vector2(0.5f, 0f);
            ur.offsetMin = Vector2.zero; ur.offsetMax = new Vector2(0f, 3f);
            seg.underline = ul;

            seg.Init();
            segs[i] = seg;
            int idx = i;
            seg.onPick = () =>
            {
                for (int j = 0; j < segs.Length; j++) segs[j].SetChosen(j == idx, false);
                PlayClick();
                onChange(idx);
            };
            seg.onCancel = GoBack;
        }
        for (int i = 0; i < n; i++) segs[i].SetChosen(i == selected, true);
        return segs;
    }

    /// <summary>Thin dark track, teal fill, glowing diamond handle, tick marks.</summary>
    CancelSlider MakeSlider(Transform p, float y, int value, TMP_FontAsset mono, Action<int> onChange)
    {
        const float TrackW = 358f;
        var hit = MakeRect(p, "Slider", TopCenter, new Vector2(1217f - 960f, -y),
                           new Vector2(TrackW + 16f, 44f), new Color(0, 0, 0, 0), true);

        var track = MakeRect(hit.transform, "Track", Stretch, Vector2.zero, Vector2.zero, new Color(0.17f, 0.23f, 0.24f));
        var tr = track.rectTransform;
        tr.anchorMin = new Vector2(0f, 0.5f); tr.anchorMax = new Vector2(1f, 0.5f);
        tr.offsetMin = new Vector2(8f, -3f); tr.offsetMax = new Vector2(-8f, 3f);

        for (int k = 0; k <= 10; k++)
            MakeRect(hit.transform, "Tick" + k, Stretch, new Vector2(-TrackW / 2f + k * TrackW / 10f, -13f),
                     new Vector2(1f, k % 5 == 0 ? 8f : 4f), new Color(0.30f, 0.40f, 0.41f));

        var fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(hit.transform, false);
        var fa = (RectTransform)fillArea.transform;
        fa.anchorMin = new Vector2(0f, 0.5f); fa.anchorMax = new Vector2(1f, 0.5f);
        fa.offsetMin = new Vector2(8f, -3f); fa.offsetMax = new Vector2(-8f, 3f);
        var fill = MakeRect(fillArea.transform, "Fill", Stretch, Vector2.zero, Vector2.zero, new Color(0.31f, 0.65f, 0.65f));

        var area = new GameObject("HandleArea", typeof(RectTransform));
        area.transform.SetParent(hit.transform, false);
        var ar = (RectTransform)area.transform;
        StretchFull(ar);
        ar.offsetMin = new Vector2(8f, 0f); ar.offsetMax = new Vector2(-8f, 0f);

        var handle = MakeRect(area.transform, "Handle", Stretch, Vector2.zero, new Vector2(24f, -12f), new Color(0, 0, 0, 0), true);
        var glow = MakeRect(handle.transform, "Glow", Stretch, Vector2.zero, new Vector2(64f, 64f), new Color(teal.r, teal.g, teal.b, 0.1f));
        glow.sprite = RadialSprite(false);
        var dia = MakeRect(handle.transform, "Diamond", Stretch, Vector2.zero, new Vector2(14f, 14f), new Color(0.62f, 0.78f, 0.78f));
        dia.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);

        var s = hit.gameObject.AddComponent<CancelSlider>();
        s.transition = Selectable.Transition.None;
        s.targetGraphic = handle;
        s.fillRect = fill.rectTransform;
        s.handleRect = handle.rectTransform;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f; s.maxValue = 100f; s.wholeNumbers = true;
        s.SetValueWithoutNotify(value);
        s.diamond = dia; s.glow = glow;
        s.teal = teal;
        s.onCancel = GoBack;

        var vl = MakeText(p, "Value", value.ToString(), 26, teal, FontStyles.Normal, mono, TopCenter,
                          new Vector2(ColR - 50f - 960f, -y), new Vector2(100f, 40f), 2f);
        vl.alignment = TextAlignmentOptions.Right;
        s.valueLabel = vl;

        s.onValueChanged.AddListener(v =>
        {
            int iv = Mathf.RoundToInt(v);
            vl.text = iv.ToString();
            onChange(iv);
        });
        return s;
    }

    // ================================================================ actions
    void GoBack()
    {
        if (loading) return;
        PlayerPrefs.Save();
        StartCoroutine(LoadScene(mainMenuScene));
    }

    void ResetDefaults()
    {
        if (loading) return;
        SubjectZeroSettings.Graphics = 1;
        SubjectZeroSettings.Difficulty = 1;
        SubjectZeroSettings.Subtitles = true;
        for (int j = 0; j < gfxSegs.Length; j++) gfxSegs[j].SetChosen(j == 1, false);
        for (int j = 0; j < diffSegs.Length; j++) diffSegs[j].SetChosen(j == 1, false);
        for (int j = 0; j < subSegs.Length; j++) subSegs[j].SetChosen(j == 0, false);
        masterSlider.value = 80f;
        musicSlider.value = 60f;
        PlayClick();
    }

    IEnumerator LoadScene(string scene)
    {
        if (loading) yield break;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError($"[Settings] Scene '{scene}' is not in the Build Profiles scene list.");
            yield break;
        }
        loading = true;
        yield return FadeTo(1f, 0.7f);
        SceneManager.LoadScene(scene);
    }

    void Focus(Selectable item)
    {
        if (item != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(item.gameObject);
    }

    void PlayHover() { if (hoverClip) sfx.PlayOneShot(hoverClip, 0.6f); }
    void PlayClick() { if (clickClip) sfx.PlayOneShot(clickClip, 0.9f); }

    // ================================================================ effects
    IEnumerator Intro()
    {
        fade.alpha = 1f; cardGroup.alpha = 0f;
        for (int i = 0; i < rowGroups.Length; i++) rowGroups[i].alpha = 0f;
        yield return null;
        Focus(firstSetting);
        float t = 0f;
        while (t < 2.2f)
        {
            t += Time.unscaledDeltaTime;
            fade.alpha = 1f - Mathf.SmoothStep(0f, 1f, t / 1.1f);
            cardGroup.alpha = Mathf.SmoothStep(0f, 1f, (t - 0.15f) / 0.7f);
            for (int i = 0; i < rowGroups.Length; i++)
            {
                float a = Mathf.SmoothStep(0f, 1f, (t - 0.45f - 0.09f * i) / 0.5f);
                rowGroups[i].alpha = a;
                rowRoots[i].anchoredPosition = new Vector2(-50f * (1f - a), 0f);
            }
            yield return null;
        }
        fade.alpha = 0f; cardGroup.alpha = 1f;
        for (int i = 0; i < rowGroups.Length; i++) { rowGroups[i].alpha = 1f; rowRoots[i].anchoredPosition = Vector2.zero; }
    }

    IEnumerator FadeTo(float target, float time)
    {
        float start = fade.alpha, t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            fade.alpha = Mathf.Lerp(start, target, t / time);
            yield return null;
        }
        fade.alpha = target;
    }

    /// <summary>Light-bulb flicker: dims the title and ceiling light for a few frames.</summary>
    IEnumerator FlickerLoop()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(3f, 8f));
            int n = UnityEngine.Random.Range(2, 6);
            for (int i = 0; i < n; i++)
            {
                flick = UnityEngine.Random.Range(0.2f, 0.65f);
                yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(0.03f, 0.09f));
                flick = 1f;
                yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(0.03f, 0.12f));
            }
            flick = 1f;
        }
    }

    /// <summary>Rare red/teal title glitch.</summary>
    IEnumerator GlitchLoop()
    {
        yield return null;
        var basePos = titleText.rectTransform.anchoredPosition;
        while (true)
        {
            yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(5f, 11f));
            int n = UnityEngine.Random.Range(3, 7);
            for (int i = 0; i < n; i++)
            {
                float dx = UnityEngine.Random.Range(-10f, 10f);
                titleText.rectTransform.anchoredPosition = basePos + new Vector2(dx * 0.5f, 0f);
                titleGhost.rectTransform.anchoredPosition = basePos + new Vector2(-dx, UnityEngine.Random.Range(-3f, 3f));
                titleGhost.alpha = UnityEngine.Random.Range(0.4f, 0.85f);
                yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(0.03f, 0.07f));
            }
            titleText.rectTransform.anchoredPosition = basePos;
            titleGhost.rectTransform.anchoredPosition = basePos;
            titleGhost.alpha = 0f;
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime, time = Time.unscaledTime;

        // title glow + flicker
        if (titleMat != null)
        {
            float breathe = 0.5f + 0.1f * Mathf.Sin(time * 1.3f);
            titleMat.SetColor(ShaderUtilities.ID_GlowColor, new Color(teal.r, teal.g, teal.b, breathe * flick));
            titleText.alpha = Mathf.Lerp(0.55f, 1f, flick);
        }

        // ceiling light + heartbeat vignette
        ceiling.color = new Color(0.30f, 0.62f, 0.62f, 0.16f * Mathf.Lerp(0.35f, 1f, flick) * (0.92f + 0.08f * Mathf.Sin(time * 2.1f)));
        float ph = Mathf.Repeat(time * 1.05f, 1f);
        float beat = Mathf.Exp(-Mathf.Pow((ph - 0.06f) * 16f, 2f)) + 0.55f * Mathf.Exp(-Mathf.Pow((ph - 0.30f) * 16f, 2f));
        vignette.color = new Color(0f, 0f, 0f, 0.50f + 0.14f * beat);

        // scanline roll + animated film grain
        var r = scanlines.uvRect;
        r.y = Mathf.Repeat(r.y + dt * 0.15f, 1f);
        scanlines.uvRect = r;
        grainTimer -= dt;
        if (grainTimer <= 0f)
        {
            grainTimer = 0.07f;
            var gr = grain.uvRect;
            gr.x = UnityEngine.Random.value; gr.y = UnityEngine.Random.value;
            grain.uvRect = gr;
        }

        // fog drift
        fog1.anchoredPosition = new Vector2(-300f + Mathf.Sin(time * 0.07f) * 220f, -700f + Mathf.Sin(time * 0.05f) * 40f);
        fog2.anchoredPosition = new Vector2(400f + Mathf.Sin(time * 0.05f + 2f) * 260f, -450f + Mathf.Sin(time * 0.06f) * 50f);

        // dust
        for (int i = 0; i < dust.Length; i++)
        {
            var p = dust[i].anchoredPosition;
            p.y += dustSpeed[i] * dt;
            p.x += Mathf.Sin(time * 0.4f + dustPhase[i]) * dustDrift[i] * dt;
            if (p.y > 20f) { p.y = -1100f; p.x = UnityEngine.Random.Range(-960f, 960f); }
            dust[i].anchoredPosition = p;
            float a = 0.10f + 0.22f * (0.5f + 0.5f * Mathf.Sin(time * 0.9f + dustPhase[i]));
            dustImg[i].color = new Color(0.7f, 0.95f, 0.93f, a);
        }

        // REC indicator
        bool on = Mathf.Repeat(time, 1.2f) < 0.8f;
        recDot.color = new Color(blood.r, blood.g, blood.b, on ? 1f : 0.15f);
        int sec = (int)time;
        if (sec != lastSec)
        {
            lastSec = sec;
            recText.text = string.Format("REC  {0:00}:{1:00}:{2:00}", sec / 3600, (sec / 60) % 60, sec % 60);
        }

        // row highlight follows keyboard / mouse focus
        var cur = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        int fr = -1;
        if (cur != null)
            for (int i = 0; i < rowSel.Length; i++)
                for (int j = 0; j < rowSel[i].Length; j++)
                    if (rowSel[i][j] != null && rowSel[i][j].gameObject == cur) fr = i;
        for (int i = 0; i < rowFocus.Length; i++)
        {
            rowFocus[i] = Mathf.MoveTowards(rowFocus[i], i == fr ? 1f : 0f, dt * 6f);
            float e = rowFocus[i];
            bands[i].color = new Color(teal.r, teal.g, teal.b, 0.08f * e);
            bars[i].color = new Color(teal.r, teal.g, teal.b, e);
            rowLabels[i].color = Color.Lerp(LabelCol, Bright, e);
        }

        // keep keyboard focus after clicking empty space
        if (!loading && EventSystem.current != null && cur == null) Focus(firstSetting);
    }

    // ================================================================ helpers
    static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
    static readonly Vector2 BottomRight = new Vector2(1f, 0f);
    static readonly Vector2 Stretch = new Vector2(0.5f, 0.5f);

    static Vector2 PivotFor(Vector2 a) { return (a == TopCenter || a == Stretch) ? new Vector2(0.5f, 0.5f) : a; }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static Image MakeRect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color c, bool raycast = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = PivotFor(anchor);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = raycast;
        return img;
    }

    static TMP_Text MakeText(Transform parent, string name, string s, float size, Color c, FontStyles style,
                             TMP_FontAsset font, Vector2 anchor, Vector2 pos, Vector2 box, float spacing)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = PivotFor(anchor);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font) t.font = font;
        t.text = s;
        t.fontSize = size;
        t.color = c;
        t.fontStyle = style;
        t.characterSpacing = spacing;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.richText = false;
        t.raycastTarget = false;
        return t;
    }

    MenuItem MakeItem(Transform parent, string text, float yFromTop, TMP_FontAsset font, Action onActivate)
    {
        var go = new GameObject("Item_" + text, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = TopCenter; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0, -yFromTop);
        rt.sizeDelta = new Vector2(430, 66);

        var hit = go.GetComponent<Image>();
        hit.color = new Color(0, 0, 0, 0);   // invisible but still hoverable
        hit.raycastTarget = true;

        var item = go.AddComponent<MenuItem>();
        item.targetGraphic = hit;
        item.owner = this;
        item.idle = idle;
        item.lit = teal;
        item.onActivate = onActivate;

        var border = MakeRect(go.transform, "Border", Stretch, Vector2.zero,
                              new Vector2(340f + 2f * GlowPad, 58f + 2f * GlowPad), teal);
        border.sprite = BorderSprite();
        border.type = Image.Type.Sliced;
        item.border = border;
        item.alwaysShowBorder = alwaysShowBorders;

        var lbl = MakeText(go.transform, "Label", text, 34, idle, FontStyles.Normal, font,
                           Stretch, Vector2.zero, Vector2.zero, 4f);
        StretchFull(lbl.rectTransform);
        item.label = lbl;
        item.Init();
        return item;
    }

    static TMP_FontAsset BuildFont(TMP_FontAsset assigned, Font source, params string[] osNames)
    {
        if (assigned != null) return assigned;
        if (source != null)
        {
            var fa = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                                                   AtlasPopulationMode.Dynamic, true);
            if (fa != null) return fa;
        }
        foreach (var n in osNames)
        {
            try { var fa = TMP_FontAsset.CreateFontAsset(n, "Regular", 90); if (fa != null) return fa; }
            catch (Exception) { }
        }
        Debug.LogWarning("[MainMenu] No serif font found - assign serifFont or serifSource in the Inspector.");
        return TMP_Settings.defaultFontAsset;
    }

    static Sprite borderSprite;
    /// <summary>Sliced rounded-rect outline with soft outer glow (white, tinted by Image.color).</summary>
    static Sprite BorderSprite()
    {
        if (borderSprite != null) return borderSprite;
        const int S = 64;
        const float r = 5f;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
        { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        float half = S / 2f - GlowPad;
        float hx = half - r, hy = half - r;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - S / 2f) - hx;
                float dy = Mathf.Abs(y + 0.5f - S / 2f) - hy;
                float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude;
                float inside = Mathf.Min(Mathf.Max(dx, dy), 0f);
                float d = outside + inside - r;                         // <0 inside the box
                float line = Mathf.Exp(-(d * d) / (2f * 0.9f * 0.9f));  // crisp border line
                float glowOut = d > 0f ? Mathf.Exp(-d / 5f) * 0.45f : 0f;
                float glowIn = d <= 0f ? Mathf.Exp(d / 5f) * 0.18f : 0f;
                float fill = d < 0f ? 0.05f : 0f;
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(line + glowOut + glowIn + fill)));
            }
        tex.Apply();
        borderSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f,
                                     0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
        return borderSprite;
    }

    static Sprite RadialSprite(bool vignette)
    {
        const int S = 256;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(S / 2f, S / 2f)) / (S / 2f);
                float a = vignette ? Mathf.SmoothStep(0.55f, 1.35f, d)        // dark edges
                                   : Mathf.Pow(Mathf.Clamp01(1f - d), 2f);    // soft glow
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
    }

    // ================================================================ button
    /// <summary>One option of a segmented control.</summary>
    public class SegmentButton : Selectable, IPointerClickHandler, ISubmitHandler, ICancelHandler
    {
        public SubjectZeroSettingsMenu owner;
        public Image bg, underline;
        public TMP_Text label;
        public Color teal;
        public Action onPick, onCancel;

        static readonly Color Dark = new Color(0.022f, 0.034f, 0.040f);
        static readonly Color Hover = new Color(0.08f, 0.17f, 0.18f);
        static readonly Color Chosen = new Color(0.31f, 0.65f, 0.65f);
        static readonly Color ChosenHover = new Color(0.42f, 0.80f, 0.78f);
        static readonly Color ChosenText = new Color(0.015f, 0.06f, 0.07f);
        static readonly Color IdleText = new Color(0.90f, 0.92f, 0.91f);

        bool chosen;
        float focus, sel, e;

        public void Init() { transition = Transition.None; }

        public void SetChosen(bool v, bool snap)
        {
            chosen = v;
            if (label != null) label.fontStyle = v ? FontStyles.Bold : FontStyles.Normal;
            if (snap) sel = v ? 1f : 0f;
        }

        public override void OnPointerEnter(PointerEventData d) { base.OnPointerEnter(d); if (IsInteractable()) Select(); }
        public override void OnSelect(BaseEventData d) { base.OnSelect(d); focus = 1f; if (owner) owner.PlayHover(); }
        public override void OnDeselect(BaseEventData d) { base.OnDeselect(d); focus = 0f; }
        public void OnPointerClick(PointerEventData d)
        {
            if (d.button == PointerEventData.InputButton.Left && IsInteractable()) onPick?.Invoke();
        }
        public void OnSubmit(BaseEventData d) { if (IsInteractable()) onPick?.Invoke(); }
        public void OnCancel(BaseEventData d) { onCancel?.Invoke(); }

        void Update()
        {
            e = Mathf.MoveTowards(e, focus, Time.unscaledDeltaTime * 8f);
            sel = Mathf.MoveTowards(sel, chosen ? 1f : 0f, Time.unscaledDeltaTime * 10f);
            bg.color = Color.Lerp(Color.Lerp(Dark, Hover, e), Color.Lerp(Chosen, ChosenHover, e), sel);
            label.color = Color.Lerp(Color.Lerp(IdleText, teal, e), ChosenText, sel);
            var uc = Color.Lerp(teal, new Color(0.85f, 1f, 1f), sel);
            uc.a = e;
            underline.color = uc;
        }
    }

    /// <summary>Slider: 5 per arrow press, glowing handle when focused, Esc = back.</summary>
    public class CancelSlider : Slider, ICancelHandler
    {
        public Action onCancel;
        public Image diamond, glow;
        public TMP_Text valueLabel;
        public Color teal;

        float focus, e;

        public override void OnPointerEnter(PointerEventData d) { base.OnPointerEnter(d); if (IsInteractable()) Select(); }
        public override void OnSelect(BaseEventData d) { base.OnSelect(d); focus = 1f; }
        public override void OnDeselect(BaseEventData d) { base.OnDeselect(d); focus = 0f; }
        public void OnCancel(BaseEventData d) { onCancel?.Invoke(); }

        public override void OnMove(AxisEventData d)
        {
            if (IsActive() && IsInteractable() && (d.moveDir == MoveDirection.Left || d.moveDir == MoveDirection.Right))
            {
                value += d.moveDir == MoveDirection.Right ? 5f : -5f;
                d.Use();
                return;
            }
            base.OnMove(d);
        }

        void Update()
        {
            e = Mathf.MoveTowards(e, focus, Time.unscaledDeltaTime * 8f);
            if (diamond != null)
            {
                diamond.color = Color.Lerp(new Color(0.62f, 0.78f, 0.78f), new Color(0.88f, 1f, 0.98f), e);
                diamond.rectTransform.localScale = Vector3.one * (1f + 0.35f * e);
            }
            if (glow != null) glow.color = new Color(teal.r, teal.g, teal.b, 0.10f + 0.40f * e);
            if (valueLabel != null)
                valueLabel.color = Color.Lerp(new Color(0.40f, 0.75f, 0.74f), new Color(0.62f, 0.96f, 0.94f), e);
        }
    }

    /// <summary>Selectable text button: hover = select, teal glow, scale + letter-spacing.</summary>
    public class MenuItem : Selectable, IPointerClickHandler, ISubmitHandler, ICancelHandler
    {
        public SubjectZeroSettingsMenu owner;
        public TMP_Text label;
        public Action onActivate, onCancel;
        public Action<int> onHorizontal;
        public Color idle, lit;
        public Image border;
        public bool alwaysShowBorder;

        float t, target;
        Material mat;

        public void Init()
        {
            transition = Transition.None;
            var nav = navigation; nav.mode = Navigation.Mode.Vertical; navigation = nav;
            mat = label.fontMaterial;
            mat.EnableKeyword(ShaderUtilities.Keyword_Glow);
            mat.SetFloat(ShaderUtilities.ID_GlowOffset, 0f);
            mat.SetFloat(ShaderUtilities.ID_GlowInner, 0.05f);
            mat.SetFloat(ShaderUtilities.ID_GlowOuter, 0.4f);
            mat.SetFloat(ShaderUtilities.ID_GlowPower, 0.5f);
            mat.SetColor(ShaderUtilities.ID_GlowColor, new Color(lit.r, lit.g, lit.b, 0f));
            label.UpdateMeshPadding();
        }

        public override void OnPointerEnter(PointerEventData e)
        {
            base.OnPointerEnter(e);
            if (IsInteractable()) Select();
        }

        public override void OnSelect(BaseEventData e)
        {
            base.OnSelect(e);
            target = 1f;
            if (owner) owner.PlayHover();
        }

        public override void OnDeselect(BaseEventData e) { base.OnDeselect(e); target = 0f; }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && IsInteractable()) Activate();
        }

        public void OnSubmit(BaseEventData e) { if (IsInteractable()) Activate(); }
        public void OnCancel(BaseEventData e) { onCancel?.Invoke(); }

        public override void OnMove(AxisEventData e)
        {
            if (onHorizontal != null && (e.moveDir == MoveDirection.Left || e.moveDir == MoveDirection.Right))
            {
                onHorizontal(e.moveDir == MoveDirection.Right ? 1 : -1);
                if (owner) owner.PlayClick();
                e.Use();
                return;
            }
            base.OnMove(e);
        }

        void Activate()
        {
            if (owner) owner.PlayClick();
            onActivate?.Invoke();
        }

        void Update()
        {
            if (label == null) return;
            t = Mathf.MoveTowards(t, target, Time.unscaledDeltaTime * 7f);
            float e = t * t * (3f - 2f * t);

            Color c = IsInteractable() ? Color.Lerp(idle, lit, e) : new Color(idle.r * .4f, idle.g * .4f, idle.b * .4f, 1f);
            label.color = c;
            label.rectTransform.localScale = Vector3.one * (1f + 0.07f * e);
            label.characterSpacing = 4f + 3f * e;
            if (border != null)
            {
                float a = alwaysShowBorder ? Mathf.Lerp(0.22f, 1f, e) : e;
                a *= 1f + 0.1f * e * Mathf.Sin(Time.unscaledTime * 3f);
                if (!IsInteractable()) a *= 0.3f;
                border.color = new Color(lit.r, lit.g, lit.b, Mathf.Clamp01(a));
            }
            if (mat != null)
                mat.SetColor(ShaderUtilities.ID_GlowColor, new Color(lit.r, lit.g, lit.b, 0.55f * e));
        }
    }
}

/// <summary>
/// Saved player settings. Read these from your game scripts, e.g.
///   if (SubjectZeroSettings.Subtitles) ShowSubtitle(...);
///   enemyDamage *= SubjectZeroSettings.Difficulty == 0 ? 0.6f : SubjectZeroSettings.Difficulty == 2 ? 1.4f : 1f;
///   musicSource.volume = SubjectZeroSettings.Music / 100f;
/// Master volume and graphics preset are applied automatically in every scene.
/// </summary>
public static class SubjectZeroSettings
{
    const string GfxKey = "SZ_Gfx", DiffKey = "SZ_Difficulty", SubKey = "SZ_Subtitles",
                 MasterKey = "SZ_Master", MusicKey = "SZ_Music";

    /// <summary>0 = Low, 1 = Medium, 2 = High: the Quality levels named in QualityNames. High is the default.</summary>
    public static int Graphics
    {
        get { return PlayerPrefs.GetInt(GfxKey, 2); }
        set { PlayerPrefs.SetInt(GfxKey, Mathf.Clamp(value, 0, 2)); ApplyGraphics(); }
    }

    /// <summary>0 = Easy, 1 = Normal, 2 = Hard.</summary>
    public static int Difficulty
    {
        get { return PlayerPrefs.GetInt(DiffKey, 1); }
        set { PlayerPrefs.SetInt(DiffKey, Mathf.Clamp(value, 0, 2)); }
    }

    public static bool Subtitles
    {
        get { return PlayerPrefs.GetInt(SubKey, 1) == 1; }
        set { PlayerPrefs.SetInt(SubKey, value ? 1 : 0); }
    }

    /// <summary>0-100</summary>
    public static int Master
    {
        get { return PlayerPrefs.GetInt(MasterKey, 80); }
        set { value = Mathf.Clamp(value, 0, 100); PlayerPrefs.SetInt(MasterKey, value); AudioListener.volume = value / 100f; }
    }

    /// <summary>0-100 (apply to your music AudioSource yourself)</summary>
    public static int Music
    {
        get { return PlayerPrefs.GetInt(MusicKey, 60); }
        set { PlayerPrefs.SetInt(MusicKey, Mathf.Clamp(value, 0, 100)); }
    }

    // ---- added with the options screen (gameplay, controls, video)
    static int I(string k, int d) => PlayerPrefs.GetInt(k, d);

    /// <summary>Mouse sensitivity 1-100 (35 = the original 0.15 degrees per pixel).</summary>
    public static int Sensitivity { get => I("SZ_Sens", 35); set => PlayerPrefs.SetInt("SZ_Sens", Mathf.Clamp(value, 1, 100)); }
    public static float LookDegreesPerPixel => Mathf.Lerp(0.03f, 0.40f, (Sensitivity - 1) / 99f);
    public static bool InvertY { get => I("SZ_InvertY", 0) == 1; set => PlayerPrefs.SetInt("SZ_InvertY", value ? 1 : 0); }
    /// <summary>Vertical field of view, 60-100 degrees.</summary>
    public static int FieldOfView { get => I("SZ_Fov", 75); set => PlayerPrefs.SetInt("SZ_Fov", Mathf.Clamp(value, 60, 100)); }
    /// <summary>0-100, 50 = unchanged. Applied as post exposure by SZRuntime.</summary>
    public static int Brightness { get => I("SZ_Bright", 50); set => PlayerPrefs.SetInt("SZ_Bright", Mathf.Clamp(value, 0, 100)); }
    public static float ExposureOffset => (Brightness - 50) / 50f * 1.2f;
    /// <summary>0 = fullscreen window, 1 = windowed.</summary>
    public static int DisplayMode { get => I("SZ_Display", 0); set { PlayerPrefs.SetInt("SZ_Display", Mathf.Clamp(value, 0, 1)); ApplyDisplay(); } }
    /// <summary>Index into Screen.resolutions (-1 = the desktop resolution).</summary>
    public static int ResolutionIndex { get => I("SZ_Res", -1); set { PlayerPrefs.SetInt("SZ_Res", value); ApplyDisplay(); } }
    public static bool VSync { get => I("SZ_VSync", 1) == 1; set { PlayerPrefs.SetInt("SZ_VSync", value ? 1 : 0); QualitySettings.vSyncCount = value ? 1 : 0; } }
    /// <summary>0 small, 1 medium, 2 large.</summary>
    public static int SubtitleSize { get => I("SZ_SubSize", 1); set => PlayerPrefs.SetInt("SZ_SubSize", Mathf.Clamp(value, 0, 2)); }
    public static float SubtitleScale => new[] { 0.85f, 1f, 1.3f }[SubtitleSize];
    public static bool Hints { get => I("SZ_Hints", 1) == 1; set => PlayerPrefs.SetInt("SZ_Hints", value ? 1 : 0); }
    public static bool Crosshair { get => I("SZ_Cross", 1) == 1; set => PlayerPrefs.SetInt("SZ_Cross", value ? 1 : 0); }
    public static bool ObjectiveOnHud { get => I("SZ_ObjHud", 1) == 1; set => PlayerPrefs.SetInt("SZ_ObjHud", value ? 1 : 0); }

    public static void ApplyDisplay()
    {
        if (Application.isEditor) return;
        var mode = DisplayMode == 0 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        var list = Screen.resolutions;
        int ri = ResolutionIndex;
        if (ri >= 0 && ri < list.Length) Screen.SetResolution(list[ri].width, list[ri].height, mode);
        else Screen.fullScreenMode = mode;
    }

    public static void ResetAll()
    {
        foreach (var k in new[] { "SZ_Gfx", "SZ_Difficulty", "SZ_Subtitles", "SZ_Master", "SZ_Music", "SZ_Sens", "SZ_InvertY", "SZ_Fov",
                                  "SZ_Bright", "SZ_Display", "SZ_Res", "SZ_VSync", "SZ_SubSize", "SZ_Hints", "SZ_Cross", "SZ_ObjHud" })
            PlayerPrefs.DeleteKey(k);
        ApplyAll();
    }

    /// <summary>Quality level names for Low, Medium and High (Project Settings > Quality).</summary>
    public static readonly string[] QualityNames = { "Mobile", "Medium", "PC" };

    /// <summary>The Quality level index a preset uses (-1 if that level is missing).</summary>
    public static int QualityIndexFor(int preset)
    {
        return System.Array.IndexOf(QualitySettings.names, QualityNames[Mathf.Clamp(preset, 0, 2)]);
    }

    public static void ApplyGraphics()
    {
        int level = QualityIndexFor(Graphics);
        if (level < 0) return;                          // keep the project default if the level is missing
        if (QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
    }

    public static void ApplyAll()
    {
        ApplyGraphics();
        AudioListener.volume = Master / 100f;
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        ApplyDisplay();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { ApplyAll(); }
}