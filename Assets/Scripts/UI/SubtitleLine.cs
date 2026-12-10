using UnityEngine;

/// <summary>
/// Shows one subtitle line (for a sound played by an Inspector event, like the Listener's "Don't come down.").
/// Call Show() from the same event that plays the sound.
/// </summary>
public class SubtitleLine : MonoBehaviour
{
    public string speaker = "";
    [TextArea] public string text = "";
    public float seconds = 2.5f;

    public void Show()
    {
        if (SubtitleDisplay.Instance != null) SubtitleDisplay.Instance.ShowLine(speaker, text, seconds);
    }
}
