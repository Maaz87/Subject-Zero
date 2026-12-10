using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Singleton HUD component handling playback of audio tapes and synchronized subtitles.
/// Plays TapeData.audioClip via AudioSource, advances timed subtitles pausing when Time.timeScale == 0f,
/// stops/replaces active tapes, and saves transcript to FragmentInventory.Instance.
/// </summary>
public class SubtitleDisplay : MonoBehaviour
{
    public static SubtitleDisplay Instance { get; private set; }

    [Header("UI References")]
    public TextMeshProUGUI speakerText;
    public TextMeshProUGUI subtitleText;
    public GameObject subtitlePanel;

    [Header("Audio Reference")]
    public AudioSource audioSource;

    private TapeData currentTape;
    private float tapePlaybackTime;
    private bool isPlayingTape;

    void Awake()
    {
        Instance = this;
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
        }
        if (subtitlePanel != null)
            subtitlePanel.SetActive(false);
    }

    public void PlayTape(TapeData tape)
    {
        if (tape == null) return;

        // Stop current tape if playing
        if (isPlayingTape)
        {
            StopTape();
        }

        currentTape = tape;
        tapePlaybackTime = 0f;
        isPlayingTape = true;

        if (audioSource != null && tape.audioClip != null)
        {
            audioSource.clip = tape.audioClip;
            audioSource.Play();
        }

        if (subtitlePanel != null)
            subtitlePanel.SetActive(SubjectZeroSettings.Subtitles);   // Settings > Subtitles ON/OFF

        // Optionally add transcript to journal immediately or upon completion
        if (tape.addToJournal && FragmentInventory.Instance != null)
        {
            string body = BuildTranscript(tape);
            FragmentInventory.Instance.Add(tape.id, tape.tapeTitle, body);
        }
    }

    public void StopTape()
    {
        if (!isPlayingTape) return;

        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        isPlayingTape = false;
        currentTape = null;
        tapePlaybackTime = 0f;

        if (subtitlePanel != null)
            subtitlePanel.SetActive(false);
        if (speakerText != null) speakerText.text = "";
        if (subtitleText != null) subtitleText.text = "";
    }

    float lineTimer;

    /// <summary>Shows one spoken line (a voice in the world, not a tape) for a few seconds.
    /// Ignored while a tape is playing, and hidden when Subtitles are off in Settings.</summary>
    public void ShowLine(string speaker, string line, float seconds)
    {
        if (isPlayingTape) return;
        if (speakerText != null) speakerText.text = speaker;
        if (subtitleText != null) subtitleText.text = line;
        if (subtitlePanel != null) subtitlePanel.SetActive(SubjectZeroSettings.Subtitles && !string.IsNullOrEmpty(line));
        lineTimer = seconds;
    }

    void Update()
    {
        if (!isPlayingTape && lineTimer > 0f)
        {
            lineTimer -= Time.deltaTime;
            if (lineTimer <= 0f)
            {
                if (subtitlePanel != null) subtitlePanel.SetActive(false);
                if (speakerText != null) speakerText.text = "";
                if (subtitleText != null) subtitleText.text = "";
            }
        }
        if (!isPlayingTape || currentTape == null) return;

        // Pause timer if game is paused
        if (Mathf.Approximately(Time.timeScale, 0f)) return;

        tapePlaybackTime += Time.deltaTime;

        // Check if audio finished or time exceeded clip duration (or cue duration if no clip)
        float maxDuration = currentTape.audioClip != null ? currentTape.audioClip.length : 20f;
        foreach (var cue in currentTape.cues)
        {
            float cueEnd = cue.startTime + cue.duration;
            if (cueEnd > maxDuration) maxDuration = cueEnd;
        }

        if ((audioSource != null && !audioSource.isPlaying && tapePlaybackTime > 1f && currentTape.audioClip != null) || 
            (tapePlaybackTime >= maxDuration + 1f))
        {
            StopTape();
            return;
        }

        // Find active subtitle cue
        string activeSpeaker = "";
        string activeLine = "";

        foreach (var cue in currentTape.cues)
        {
            if (tapePlaybackTime >= cue.startTime && tapePlaybackTime <= cue.startTime + cue.duration)
            {
                activeSpeaker = cue.speaker;
                activeLine = cue.line;
                break;
            }
        }

        if (speakerText != null) speakerText.text = activeSpeaker;
        if (subtitleText != null) subtitleText.text = activeLine;
    }

    string BuildTranscript(TapeData tape)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("<b>Transcript: " + tape.tapeTitle + "</b>\n");
        foreach (var cue in tape.cues)
        {
            string linePrefix = string.IsNullOrEmpty(cue.speaker) ? "" : $"[{cue.speaker}]: ";
            sb.AppendLine($"{linePrefix}{cue.line}");
        }
        return sb.ToString();
    }
}
