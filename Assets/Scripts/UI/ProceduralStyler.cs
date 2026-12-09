using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[ExecuteInEditMode]
public class ProceduralStyler : MonoBehaviour
{
    [Header("Colors")]
    public Color tealColor = new Color(0.53f, 0.85f, 0.83f);              // border + idle text
    public Color activeBg = new Color(0.53f, 0.85f, 0.83f);               // solid fill when active / pressed
    public Color hoverBg = new Color(0.53f, 0.85f, 0.83f, 0.25f);         // soft fill on hover
    public Color idleBg = new Color(0.53f, 0.85f, 0.83f, 0f);             // transparent fill when idle
    public Color activeText = new Color(0.05f, 0.15f, 0.17f);             // dark text on the teal fill

    [Header("Sprites (auto-generated if empty)")]
    public Sprite borderSprite;
    public Sprite fillSprite;
    public Sprite diamondSprite;

    // Which button is active in each segment group
    readonly Dictionary<Transform, Button> selected = new Dictionary<Transform, Button>();

    void OnEnable()
    {
        GenerateSprites();
        ApplyStyles();
    }

    void Start()
    {
        if (!Application.isPlaying) return;

        foreach (var btn in GetComponentsInChildren<Button>(true))
        {
            if (!IsSegment(btn)) continue;
            Button b = btn;
            b.onClick.AddListener(() => Select(b));
        }
    }

    // ---------- Sprites ----------
    void GenerateSprites()
    {
        if (borderSprite == null)
        {
            const int size = 64, thickness = 2;
            var tex = new Texture2D(size, size) { filterMode = FilterMode.Point };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, (x < thickness || x >= size - thickness || y < thickness || y >= size - thickness) ? Color.white : Color.clear);
            tex.Apply();
            borderSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
        }

        if (fillSprite == null)
        {
            var tex = new Texture2D(4, 4);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            fillSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        }

        if (diamondSprite == null)
        {
            const int size = 32;
            var tex = new Texture2D(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, (Mathf.Abs(x - size / 2) + Mathf.Abs(y - size / 2)) < (size / 2 - 2) ? Color.white : Color.clear);
            tex.Apply();
            diamondSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }

    // ---------- Buttons ----------
    static bool IsSegment(Button btn)
    {
        return btn.transform.parent != null && btn.transform.parent.name.ToLower().Contains("segment");
    }

    static bool IsDefaultSelected(string name)
    {
        string n = name.ToLower();
        return n.Contains("med") || n.Contains("normal") || n.Contains("onbtn");
    }

    void ApplyStyles()
    {
        foreach (var btn in GetComponentsInChildren<Button>(true))
        {
            bool segment = IsSegment(btn);
            bool isSelected = false;

            if (segment)
            {
                Button chosen;
                isSelected = selected.TryGetValue(btn.transform.parent, out chosen)
                    ? chosen == btn
                    : IsDefaultSelected(btn.name);
            }

            StyleButton(btn, isSelected);
        }

        StyleSliders();
    }

    void StyleButton(Button btn, bool isSelected)
    {
        Image fill = btn.GetComponent<Image>();
        TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (fill == null) return;

        // Button image = fill (tinted by the Button's color block)
        fill.sprite = fillSprite;
        fill.type = Image.Type.Simple;
        fill.color = Color.white;
        btn.targetGraphic = fill;

        // Border child = always visible
        EnsureBorder(btn.transform);

        // Hover / pressed / normal states
        btn.transition = Selectable.Transition.ColorTint;
        ColorBlock cb = btn.colors;
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        cb.normalColor = isSelected ? activeBg : idleBg;
        cb.highlightedColor = isSelected ? Color.Lerp(activeBg, Color.white, 0.2f) : hoverBg;
        cb.pressedColor = activeBg;
        cb.selectedColor = cb.normalColor; // stops the button staying "highlighted" after a click
        btn.colors = cb;

        if (txt != null)
        {
            txt.color = isSelected ? activeText : tealColor;
            txt.fontStyle = isSelected ? FontStyles.Bold : FontStyles.Normal;
        }
    }

    void EnsureBorder(Transform btnTransform)
    {
        Transform t = btnTransform.Find("Border");
        if (t == null)
        {
            var go = new GameObject("Border", typeof(RectTransform), typeof(Image));
            t = go.transform;
            t.SetParent(btnTransform, false);
            t.SetAsFirstSibling(); // keeps the label on top
        }

        var rt = (RectTransform)t;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = t.GetComponent<Image>();
        img.sprite = borderSprite;
        img.type = Image.Type.Sliced;
        img.color = tealColor;
        img.raycastTarget = false;
    }

    // ---------- Click: make one button active per group ----------
    void Select(Button clicked)
    {
        Transform group = clicked.transform.parent;
        selected[group] = clicked;

        foreach (var btn in group.GetComponentsInChildren<Button>(true))
            if (btn.transform.parent == group)
                StyleButton(btn, btn == clicked);
    }

    // ---------- Sliders ----------
    void StyleSliders()
    {
        foreach (var slider in GetComponentsInChildren<Slider>(true))
        {
            if (slider.fillRect != null)
            {
                var fillImg = slider.fillRect.GetComponent<Image>();
                if (fillImg != null) fillImg.color = activeBg;
            }

            if (slider.handleRect != null)
            {
                var handleImg = slider.handleRect.GetComponent<Image>();
                if (handleImg != null)
                {
                    handleImg.sprite = diamondSprite;
                    handleImg.color = activeBg;
                }
            }
        }
    }
}