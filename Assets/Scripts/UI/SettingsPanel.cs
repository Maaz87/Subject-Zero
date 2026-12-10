using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Logic for the Settings screen. The UI is the normal Canvas in the SettingsMenu scene; its controls call
/// these methods from their own events in the Inspector:
///   Master slider  > On Value Changed > SettingsPanel.SetMaster (dynamic float)
///   Music slider   > On Value Changed > SettingsPanel.SetMusic  (dynamic float)
///   LOW / MEDIUM / HIGH buttons > On Click > SettingsPanel.SetGraphics (0 / 1 / 2)
///   EASY / NORMAL / HARD buttons > On Click > SettingsPanel.SetDifficulty (0 / 1 / 2)
///   ON / OFF buttons > On Click > SettingsPanel.SetSubtitles (ticked / unticked)
/// Values are saved in PlayerPrefs (SubjectZeroSettings) and used by the game.
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    [Header("Controls (to show the saved values when the screen opens)")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Button[] graphicsButtons = new Button[3];     // Low, Medium, High
    public Button[] difficultyButtons = new Button[3];   // Easy, Normal, Hard
    public Button subtitlesOnButton;
    public Button subtitlesOffButton;

    System.Collections.IEnumerator Start()
    {
        // Show the saved values without saving them again
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(Mathf.Lerp(masterSlider.minValue, masterSlider.maxValue, SubjectZeroSettings.Master / 100f));
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(Mathf.Lerp(musicSlider.minValue, musicSlider.maxValue, SubjectZeroSettings.Music / 100f));

        // Wait one frame so ProceduralStyler has hooked its highlight, then "click" the saved option in each row
        yield return null;
        Press(graphicsButtons, SubjectZeroSettings.Graphics);
        Press(difficultyButtons, SubjectZeroSettings.Difficulty);
        Button sub = SubjectZeroSettings.Subtitles ? subtitlesOnButton : subtitlesOffButton;
        if (sub != null) sub.onClick.Invoke();
    }

    static void Press(Button[] group, int i)
    {
        if (group != null && i >= 0 && i < group.Length && group[i] != null) group[i].onClick.Invoke();
    }

    public void SetMaster(float sliderValue)
    {
        SubjectZeroSettings.Master = Mathf.RoundToInt(Percent(masterSlider, sliderValue));
        PlayerPrefs.Save();
    }

    public void SetMusic(float sliderValue)
    {
        SubjectZeroSettings.Music = Mathf.RoundToInt(Percent(musicSlider, sliderValue));
        PlayerPrefs.Save();
    }

    public void SetGraphics(int level)
    {
        SubjectZeroSettings.Graphics = level;
        PlayerPrefs.Save();
    }

    public void SetDifficulty(int level)
    {
        SubjectZeroSettings.Difficulty = level;
        if (DifficultyGate.Instance != null) DifficultyGate.Instance.currentDifficulty = (DifficultyGate.DifficultyLevel)Mathf.Clamp(level, 0, 2);
        PlayerPrefs.Save();
    }

    public void SetSubtitles(bool on)
    {
        SubjectZeroSettings.Subtitles = on;
        PlayerPrefs.Save();
    }

    // slider value -> 0..100, whatever the slider's own range is
    static float Percent(Slider s, float v)
    {
        if (s == null || Mathf.Approximately(s.maxValue, s.minValue)) return Mathf.Clamp(v, 0f, 100f);
        return Mathf.InverseLerp(s.minValue, s.maxValue, v) * 100f;
    }
}
