using UnityEngine;

/// <summary>
/// Plays one TapeData (voice + subtitles) through SubtitleDisplay when Play() is called from an Inspector event.
/// Used for scripted voice moments such as The Other's gallery sighting (A3-7).
/// </summary>
public class TapeCue : MonoBehaviour
{
    public TapeData tape;
    public void Play()
    {
        if (tape != null && SubtitleDisplay.Instance != null) SubtitleDisplay.Instance.PlayTape(tape);
    }
}
