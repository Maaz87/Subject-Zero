using UnityEngine;

/// <summary>
/// Placeholder battery HUD drawn with OnGUI: 4 segments for the charge and a spare battery count.
/// It shows while the light is on, and for a few seconds after anything changes.
/// Put it on the Player root next to FlashlightController. The Canvas HUD (HUDPanel) draws it; OnGUI is only a fallback.
/// </summary>
public class FlashlightHUD : MonoBehaviour
{
    public FlashlightController flashlight;
    public float showSeconds = 3f;

    float showTimer, messageTimer;
    string message = "";
    GUIStyle label, big;

    void OnEnable()
    {
        if (flashlight == null) flashlight = FindFirstObjectByType<FlashlightController>();
        if (flashlight == null) return;
        flashlight.Changed += Poke;
        flashlight.Message += ShowMessage;
    }

    void OnDisable()
    {
        if (flashlight == null) return;
        flashlight.Changed -= Poke;
        flashlight.Message -= ShowMessage;
    }

    /// <summary>True while the battery bar should be on screen. Read by HUDPanel.</summary>
    public bool BarVisible => flashlight != null && flashlight.HasFlashlight && (flashlight.IsOn || showTimer > 0f);
    /// <summary>The short hint to show ("" when none). Read by HUDPanel.</summary>
    public string CurrentMessage => messageTimer > 0f ? message : "";

    void Poke() { showTimer = showSeconds; }

    void ShowMessage(string m)
    {
        message = m;
        messageTimer = 2f;
        Poke();
    }

    void Update()
    {
        showTimer -= Time.deltaTime;
        messageTimer -= Time.deltaTime;
    }

    void OnGUI()
    {
        if (HUDPanel.Instance != null) return;   // the Canvas HUD draws the battery bar
        if (flashlight == null || !flashlight.HasFlashlight) return;

        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            big = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
        }

        if (flashlight.IsOn || showTimer > 0f)
        {
            float x = 30f, y = Screen.height - 60f;
            int filled = Mathf.CeilToInt(flashlight.Charge / 25f);
            bool low = flashlight.Charge < 25f;

            for (int i = 0; i < 4; i++)
            {
                GUI.color = i < filled
                    ? (low ? new Color(0.9f, 0.2f, 0.2f, 0.9f) : new Color(1f, 1f, 1f, 0.9f))
                    : new Color(1f, 1f, 1f, 0.2f);
                GUI.DrawTexture(new Rect(x + i * 34f, y, 28f, 14f), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            GUI.Label(new Rect(x + 4 * 34f + 6f, y - 8f, 120f, 30f), "x" + flashlight.Batteries, label);
        }

        if (messageTimer > 0f)
            GUI.Label(new Rect(Screen.width * 0.5f - 250f, Screen.height - 120f, 500f, 40f), message, big);
    }
}
