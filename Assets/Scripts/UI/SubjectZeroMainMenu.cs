using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// SUBJECT ZERO main menu. Attach to an EMPTY GameObject in an empty scene.
/// Builds the whole UI at runtime (title, cell door, buttons, glow, scanlines,
/// vignette, flicker, fade). Needs: uGUI + TextMeshPro (TMP Essentials imported).
/// Mouse hover, arrow keys / W-S, Enter/Space and Esc (back) all work.
/// </summary>
public class SubjectZeroMainMenu : MonoBehaviour
{
    [Header("Scenes")]
    public string newGameScene = "Ward_TwoRooms";       // must be in Build Profiles > Scene List
    public string continuePrefsKey = "SZ_LastScene";    // write this from your game when saving
    public bool requireSaveForContinue = false;         // true = CONTINUE greyed out until a save exists

    [Header("Fonts (optional, otherwise OS serif/mono is used)")]
    public TMP_FontAsset serifFont;
    public TMP_FontAsset monoFont;
    public Font serifSource;            // or drag a .ttf here (e.g. Libre Baskerville) and a TMP asset is built for you
    public Font monoSource;
    public TMP_FontAsset titleFont;     // optional separate (bold) serif asset for the big title

    [Header("Colors")]
    public Color teal = new Color(0.53f, 0.85f, 0.83f);
    public Color idle = new Color(0.82f, 0.83f, 0.82f);
    public Color grey = new Color(0.60f, 0.62f, 0.62f);
    public bool alwaysShowBorders = true;   // faint glowing border on every button, bright on hover

    [Header("Text")]
    public string topLine = "PATIENT NO. 14";
    public string title = "SUBJECT\nZERO";
    public string tagline = "Some things were never meant to be separated.";
    public string buildLabel = "build 0.1";
    public string footerRight = "HOLLOWMERE RESEARCH ANNEX";

    [Header("Audio (optional)")]
    public AudioClip hoverClip;
    public AudioClip clickClip;
    public AudioClip ambientLoop;

    // ---------------------------------------------------------------- runtime
    const float RefW = 1920f, RefH = 1080f;
    const float GlowPad = 20f;

    Canvas canvas;
    CanvasGroup menuGroup, fade;
    GameObject creditsPanel, settingsPanel;
    MenuItem newGameItem, continueItem, settingsItem, creditsItem, exitItem;
    MenuItem creditsBack, settingsBack, volumeItem, fullscreenItem;
    MenuItem fallbackFocus;
    TMP_Text titleText;
    Material titleMat;
    RawImage scanlines;
    AudioSource sfx;
    float flick = 1f;
    bool loading;
    float volume = 0.7f;

    // ================================================================ setup
    void Awake()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        volume = Mathf.Max(0.2f, PlayerPrefs.GetFloat("SZ_Volume", 0.7f));
AudioListener.volume = volume;


        EnsureEventSystem();
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        BuildUI();

        if (ambientLoop != null)
        {
            var amb = gameObject.AddComponent<AudioSource>();
            amb.clip = ambientLoop; amb.loop = true; amb.volume = 0.5f; amb.Play();
        }
    }

    void Start()
    {
        StartCoroutine(Intro());
        StartCoroutine(TitleFlicker());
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

        // canvas
        var cgo = new GameObject("MainMenuCanvas", typeof(RectTransform));
        cgo.transform.SetParent(transform, false);
        canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(RefW, RefH);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();
        var root = (RectTransform)cgo.transform;

        // background + soft teal haze behind the door
        var bg = MakeRect(root, "Background", Stretch, Vector2.zero, Vector2.zero, new Color(0.018f, 0.026f, 0.03f));
        StretchFull(bg.rectTransform);
        var haze = MakeRect(root, "Haze", TopCenter, new Vector2(0, -620), new Vector2(1500, 1100), new Color(0.25f, 0.55f, 0.55f, 0.10f));
        haze.sprite = RadialSprite(false);

        // ---------- menu root
        var menuGo = new GameObject("Menu", typeof(RectTransform), typeof(CanvasGroup));
        menuGo.transform.SetParent(root, false);
        StretchFull((RectTransform)menuGo.transform);
        menuGroup = menuGo.GetComponent<CanvasGroup>();
        var m = menuGo.transform;

        // door
        MakeRect(m, "DoorFrame", TopCenter, new Vector2(0, -818), new Vector2(450, 700), new Color(0.07f, 0.16f, 0.165f));
        MakeRect(m, "Door", TopCenter, new Vector2(0, -824), new Vector2(430, 690), new Color(0.016f, 0.022f, 0.025f));
        var winGlow = MakeRect(m, "WindowGlow", TopCenter, new Vector2(0, -649), new Vector2(330, 260), new Color(0.3f, 0.7f, 0.68f, 0.16f));
        winGlow.sprite = RadialSprite(false);
        MakeRect(m, "WindowBack", TopCenter, new Vector2(0, -649), new Vector2(156, 94), new Color(0.07f, 0.16f, 0.17f));
        for (int i = 0; i < 5; i++)
            MakeRect(m, "Bar" + i, TopCenter, new Vector2(-56 + i * 28, -649), new Vector2(22, 90), new Color(0.15f, 0.33f, 0.33f));
        MakeRect(m, "Handle", TopCenter, new Vector2(119, -804), new Vector2(26, 46), new Color(0.085f, 0.115f, 0.125f));

        // heading
        MakeText(m, "TopLine", topLine, 24, grey, FontStyles.Italic, serif, TopCenter, new Vector2(0, -117), new Vector2(800, 40), 5f);
        titleText = MakeText(m, "Title", title, 112, teal, FontStyles.Bold, titleF, TopCenter, new Vector2(0, -247), new Vector2(1100, 280), 2f);
        titleText.lineSpacing = -22f;
        titleMat = titleText.fontMaterial;
        titleMat.EnableKeyword(ShaderUtilities.Keyword_Glow);
        titleMat.SetFloat(ShaderUtilities.ID_GlowOffset, 0f);
        titleMat.SetFloat(ShaderUtilities.ID_GlowInner, 0.1f);
        titleMat.SetFloat(ShaderUtilities.ID_GlowOuter, 0.55f);
        titleMat.SetFloat(ShaderUtilities.ID_GlowPower, 0.6f);
        titleText.UpdateMeshPadding();
        MakeText(m, "Tagline", tagline, 28, grey, FontStyles.Italic, serif, TopCenter, new Vector2(0, -394), new Vector2(1100, 44), 0.5f);

        // buttons
        newGameItem = MakeItem(m, "NEW GAME", 514, serif, StartNewGame);
        continueItem = MakeItem(m, "CONTINUE", 594, serif, ContinueGame);
        settingsItem = MakeItem(m, "SETTINGS", 672, serif, () => Open(settingsPanel, volumeItem));
        creditsItem = MakeItem(m, "CREDITS", 751, serif, () => Open(creditsPanel, creditsBack));
        exitItem = MakeItem(m, "EXIT", 830, serif, QuitGame);
        fallbackFocus = newGameItem;
if (requireSaveForContinue && !SaveSystem.Exists()) continueItem.interactable = false;

        // footer
        var fl = MakeText(m, "Build", buildLabel, 17, new Color(0.55f, 0.58f, 0.58f), FontStyles.Normal, mono,
                          BottomLeft, new Vector2(32, 26), new Vector2(400, 28), 2f);
        fl.alignment = TextAlignmentOptions.BottomLeft;
        var fr = MakeText(m, "Footer", footerRight, 17, new Color(0.55f, 0.58f, 0.58f), FontStyles.Normal, mono,
                          BottomRight, new Vector2(-32, 26), new Vector2(700, 28), 2f);
        fr.alignment = TextAlignmentOptions.BottomRight;

        // ---------- panels
        BuildCredits(root, serif);
        BuildSettings(root, serif);

        // ---------- screen effects (always on top, never block clicks)
        var vig = MakeRect(root, "Vignette", Stretch, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.7f));
        StretchFull(vig.rectTransform);
        vig.sprite = RadialSprite(true);

        var slGo = new GameObject("Scanlines", typeof(RectTransform), typeof(RawImage));
        slGo.transform.SetParent(root, false);
        StretchFull((RectTransform)slGo.transform);
        scanlines = slGo.GetComponent<RawImage>();
        scanlines.raycastTarget = false;
        var tex = new Texture2D(1, 3, TextureFormat.RGBA32, false)
        { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        tex.SetPixel(0, 0, new Color(0, 0, 0, 0.08f));
        tex.SetPixel(0, 1, Color.clear);
        tex.SetPixel(0, 2, Color.clear);
        tex.Apply();
        scanlines.texture = tex;
        scanlines.uvRect = new Rect(0, 0, 1, RefH / 3f);

        var fadeImg = MakeRect(root, "Fade", Stretch, Vector2.zero, Vector2.zero, Color.black);
        StretchFull(fadeImg.rectTransform);
        fade = fadeImg.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 1f; fade.blocksRaycasts = false; fade.interactable = false;
    }

    void BuildCredits(RectTransform root, TMP_FontAsset serif)
    {
        creditsPanel = MakePanel(root, "CreditsPanel");
        var p = creditsPanel.transform;
        MakeText(p, "H", "CREDITS", 64, teal, FontStyles.Bold, serif, TopCenter, new Vector2(0, -200), new Vector2(900, 90), 4f);
        MakeText(p, "Body",
            "SUBJECT ZERO\n\nGame Design  -  Your Team\nEnvironment Art  -  Your Name\nProgramming  -  Your Team\nSound  -  Your Team\n\nHollowmere Research Annex",
            30, idle, FontStyles.Normal, serif, TopCenter, new Vector2(0, -520), new Vector2(1000, 480), 2f);
        creditsBack = MakeItem(p, "BACK", 900, serif, ClosePanels);
        creditsBack.onCancel = ClosePanels;
        creditsPanel.SetActive(false);
    }

    void BuildSettings(RectTransform root, TMP_FontAsset serif)
    {
        settingsPanel = MakePanel(root, "SettingsPanel");
        var p = settingsPanel.transform;
        MakeText(p, "H", "SETTINGS", 64, teal, FontStyles.Bold, serif, TopCenter, new Vector2(0, -200), new Vector2(900, 90), 4f);

        volumeItem = MakeItem(p, "", 450, serif, () => ChangeVolume(+1));
        volumeItem.onHorizontal = ChangeVolume;
        volumeItem.onCancel = ClosePanels;
        RefreshVolumeLabel();

        fullscreenItem = MakeItem(p, "", 560, serif, ToggleFullscreen);
        fullscreenItem.onCancel = ClosePanels;
        RefreshFullscreenLabel();

        settingsBack = MakeItem(p, "BACK", 700, serif, ClosePanels);
        settingsBack.onCancel = ClosePanels;
        settingsPanel.SetActive(false);

        var hint = MakeText(p, "Hint", "Left / Right to adjust", 22, grey, FontStyles.Italic, serif,
                            TopCenter, new Vector2(0, -820), new Vector2(800, 40), 1f);
    }

    GameObject MakePanel(RectTransform root, string name)
    {
        var img = MakeRect(root, name, Stretch, Vector2.zero, Vector2.zero, new Color(0.01f, 0.014f, 0.016f, 0.96f), true);
        StretchFull(img.rectTransform);
        return img.gameObject;
    }

    // ================================================================ actions
    void StartNewGame()
{
    SaveSystem.NewGame();
    StartCoroutine(LoadScene(newGameScene));
}


   void ContinueGame()
{
    if (loading) return;
    if (SaveSystem.Exists())
    {
        loading = true;
        menuGroup.interactable = false;
        SaveSystem.Continue();
        return;
    }
    StartCoroutine(LoadScene(PlayerPrefs.GetString(continuePrefsKey, newGameScene)));
}


    void QuitGame()
    {
        if (loading) return;
        StartCoroutine(QuitRoutine());
    }

    IEnumerator QuitRoutine()
    {
        loading = true;
        yield return FadeTo(1f, 0.6f);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    IEnumerator LoadScene(string scene)
    {
        if (loading) yield break;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError($"[MainMenu] Scene '{scene}' is not in the Build Profiles scene list.");
            yield break;
        }
        loading = true;
        menuGroup.interactable = false;
        yield return FadeTo(1f, 0.9f);
        SceneManager.LoadScene(scene);
    }

    void Open(GameObject panel, MenuItem focus)
    {
        if (loading) return;
        if (EventSystem.current && EventSystem.current.currentSelectedGameObject)
        {
            var cur = EventSystem.current.currentSelectedGameObject.GetComponent<MenuItem>();
            if (cur) fallbackFocus = cur;
        }
        menuGroup.interactable = false;
        menuGroup.blocksRaycasts = false;
        panel.SetActive(true);
        Focus(focus);
    }

    void ClosePanels()
    {
        creditsPanel.SetActive(false);
        settingsPanel.SetActive(false);
        menuGroup.interactable = true;
        menuGroup.blocksRaycasts = true;
        Focus(fallbackFocus != null ? fallbackFocus : newGameItem);
    }

    void ChangeVolume(int dir)
    {
        volume = Mathf.Repeat(Mathf.Round((volume + dir * 0.1f) * 10f) / 10f, 1.1f);
        if (volume > 1f) volume = 0f;
        if (volume < 0f) volume = 1f;
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat("SZ_Volume", volume);
        RefreshVolumeLabel();
    }

    void RefreshVolumeLabel() { volumeItem.label.text = $"VOLUME   {Mathf.RoundToInt(volume * 100)}%"; }

    void ToggleFullscreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
        fullscreenItem.label.text = "FULLSCREEN   " + (Screen.fullScreen ? "OFF" : "ON"); // state flips next frame
    }

    void RefreshFullscreenLabel() { fullscreenItem.label.text = "FULLSCREEN   " + (Screen.fullScreen ? "ON" : "OFF"); }

    void Focus(MenuItem item)
    {
        if (item != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(item.gameObject);
    }

    void PlayHover() { if (hoverClip) sfx.PlayOneShot(hoverClip, 0.6f); }
    void PlayClick() { if (clickClip) sfx.PlayOneShot(clickClip, 0.9f); }

    // ================================================================ effects
    IEnumerator Intro()
    {
        fade.alpha = 1f; menuGroup.alpha = 0f;
        yield return null;
        Focus(newGameItem);
        float t = 0f;
        while (t < 1.8f)
        {
            t += Time.unscaledDeltaTime;
            fade.alpha = 1f - Mathf.SmoothStep(0f, 1f, t / 1.6f);
            menuGroup.alpha = Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 1.3f);
            yield return null;
        }
        fade.alpha = 0f; menuGroup.alpha = 1f;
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

    IEnumerator TitleFlicker()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(3f, 8f));
            int n = UnityEngine.Random.Range(2, 6);
            for (int i = 0; i < n; i++)
            {
                flick = UnityEngine.Random.Range(0.25f, 0.7f);
                yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(0.03f, 0.09f));
                flick = 1f;
                yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(0.03f, 0.12f));
            }
            flick = 1f;
        }
    }

    void Update()
    {
        // title glow breathing + flicker
        if (titleMat != null)
        {
            float breathe = 0.5f + 0.1f * Mathf.Sin(Time.unscaledTime * 1.3f);
            titleMat.SetColor(ShaderUtilities.ID_GlowColor, new Color(teal.r, teal.g, teal.b, breathe * flick));
            titleText.alpha = Mathf.Lerp(0.55f, 1f, flick);
        }

        // slow scanline roll
        if (scanlines != null)
        {
            var r = scanlines.uvRect;
            r.y = Mathf.Repeat(r.y + Time.unscaledDeltaTime * 0.15f, 1f);
            scanlines.uvRect = r;
        }

        // never lose keyboard focus after clicking on empty space
        if (!loading && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
        {
            if (settingsPanel.activeSelf) Focus(volumeItem);
            else if (creditsPanel.activeSelf) Focus(creditsBack);
            else Focus(fallbackFocus != null ? fallbackFocus : newGameItem);
        }
        else if (EventSystem.current != null && !settingsPanel.activeSelf && !creditsPanel.activeSelf)
        {
            var cur = EventSystem.current.currentSelectedGameObject;
            var mi = cur ? cur.GetComponent<MenuItem>() : null;
            if (mi != null) fallbackFocus = mi;
        }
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
    /// <summary>Selectable text button: hover = select, teal glow, scale + letter-spacing.</summary>
    public class MenuItem : Selectable, IPointerClickHandler, ISubmitHandler, ICancelHandler
    {
        public SubjectZeroMainMenu owner;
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