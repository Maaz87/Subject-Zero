using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Full-screen fade to and from black, plus a centered text card (the soft-fail message and the end card).
/// Put ONE on an empty object called ScreenFader. At the start of the game it fades in from black.
/// Drawn on its own Canvas (FaderCanvas in GameSystems: a black Image + a TextMeshPro card).
/// OnGUI is only a fallback if those are not assigned.
/// </summary>
public class ScreenFader : MonoBehaviour
{
    public static ScreenFader Instance { get; private set; }

    public float startAlpha = 1f;        // 1 = start black
    public float fadeInSeconds = 2.5f;

    [Header("Canvas")]
    public Image fadeImage;
    public TextMeshProUGUI cardText;

    float alpha, target, speed;
    string card = "";
    GUIStyle style;

    public bool IsBlack => alpha >= 0.99f;

    void Awake()
    {
        Instance = this;
        alpha = startAlpha;
        target = alpha;
        // the FadeImage is saved transparent so the other Canvases can be edited in the Scene view
        if (fadeImage != null) fadeImage.color = new Color(0f, 0f, 0f, alpha);
    }

    void Start()
    {
        FadeTo(0f, fadeInSeconds);
    }

    public void FadeTo(float a, float seconds)
    {
        target = a;
        speed = seconds <= 0f ? 999f : Mathf.Abs(a - alpha) / seconds;
    }

    public void ShowCard(string text)
    {
        card = text;
    }

    void Update()
    {
        alpha = Mathf.MoveTowards(alpha, target, speed * Time.deltaTime);

        if (fadeImage != null)
        {
            fadeImage.color = new Color(0f, 0f, 0f, alpha);
            fadeImage.raycastTarget = alpha > 0.5f;
        }
        if (cardText != null)
            cardText.text = alpha > 0.95f ? card : "";
    }

    void OnGUI()
    {
        if (fadeImage != null) return;   // the Canvas draws it

        GUI.depth = -100;

        if (alpha > 0.001f)
        {
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        if (!string.IsNullOrEmpty(card) && alpha > 0.95f)
        {
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 34, wordWrap = true };
            GUI.Label(new Rect(Screen.width * 0.1f, 0, Screen.width * 0.8f, Screen.height), card, style);
        }
    }
}
