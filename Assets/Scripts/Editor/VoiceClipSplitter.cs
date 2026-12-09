#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Editor-only. Menu: Tools > Hollowmere > Split Selected Voice Clip
// 1. Click ONE audio file in the Project window (for example Assets/Audio/Voice/Source/Voice_Take1.mp3).
// 2. Click the menu item.
// It cuts the recording at every pause (silence longer than MinGapSeconds) and saves each line as
// its own WAV in Assets/Audio/Voice/<file name>/Line_01.wav, Line_02.wav ... in the order they are heard.
// The Console lists each line with its start time and length so you can match them to the script.
// The original file is not changed. Running it again overwrites the Line_ files.
public static class VoiceClipSplitter
{
    const float SilenceThreshold = 0.02f;   // about -34 dB
    const float MinGapSeconds = 0.45f;      // a pause this long ends a line
    const float MinLineSeconds = 0.25f;     // ignore clicks and breaths shorter than this
    const float PadSeconds = 0.08f;         // keep a little air before and after each line

    [MenuItem("Tools/Hollowmere/Split Selected Voice Clip")]
    static void Split()
    {
        AudioClip clip = Selection.activeObject as AudioClip;
        if (clip == null) { Debug.LogError("VoiceClipSplitter: click one audio file in the Project window first."); return; }

        string srcPath = AssetDatabase.GetAssetPath(clip);
        AudioImporter imp = (AudioImporter)AssetImporter.GetAtPath(srcPath);
        AudioImporterSampleSettings s = imp.defaultSampleSettings;
        if (s.loadType != AudioClipLoadType.DecompressOnLoad)
        {
            s.loadType = AudioClipLoadType.DecompressOnLoad;   // needed to read the samples
            imp.defaultSampleSettings = s;
            imp.SaveAndReimport();
            clip = AssetDatabase.LoadAssetAtPath<AudioClip>(srcPath);
        }
        clip.LoadAudioData();

        int ch = clip.channels, rate = clip.frequency;
        float[] data = new float[clip.samples * ch];
        if (!clip.GetData(data, 0)) { Debug.LogError("VoiceClipSplitter: could not read samples from " + srcPath); return; }

        // Loudness per 10 ms window
        int win = rate / 100;
        int frames = clip.samples / win;
        bool[] loud = new bool[frames];
        for (int f = 0; f < frames; f++)
        {
            float peak = 0f;
            for (int i = f * win * ch; i < (f + 1) * win * ch && i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            loud[f] = peak > SilenceThreshold;
        }

        // Group loud windows into lines, splitting on long pauses
        var lines = new List<Vector2Int>();
        int gapFrames = Mathf.RoundToInt(MinGapSeconds * 100f);
        int start = -1, lastLoud = -1;
        for (int f = 0; f < frames; f++)
        {
            if (!loud[f]) continue;
            if (start < 0) start = f;
            else if (f - lastLoud > gapFrames) { lines.Add(new Vector2Int(start, lastLoud)); start = f; }
            lastLoud = f;
        }
        if (start >= 0) lines.Add(new Vector2Int(start, lastLoud));

        string outDir = "Assets/Audio/Voice/" + Path.GetFileNameWithoutExtension(srcPath);
        Directory.CreateDirectory(outDir);
        int n = 0;
        string log = "VoiceClipSplitter: " + srcPath + "\n";
        foreach (Vector2Int l in lines)
        {
            float t0 = Mathf.Max(0f, l.x / 100f - PadSeconds);
            float t1 = Mathf.Min(clip.length, (l.y + 1) / 100f + PadSeconds);
            if (t1 - t0 < MinLineSeconds) continue;
            n++;
            int s0 = Mathf.RoundToInt(t0 * rate), s1 = Mathf.RoundToInt(t1 * rate);
            string path = outDir + "/Line_" + n.ToString("00") + ".wav";
            WriteWav(path, data, s0, s1, ch, rate);
            log += "  Line_" + n.ToString("00") + "  starts " + t0.ToString("0.0") + " s, length " + (t1 - t0).ToString("0.0") + " s\n";
        }
        AssetDatabase.Refresh();
        Debug.Log(log + "Saved " + n + " lines in " + outDir + ". Click each one and press Play in the Inspector to hear it.");
    }

    static void WriteWav(string path, float[] data, int s0, int s1, int ch, int rate)
    {
        int count = (s1 - s0) * ch;
        using (var bw = new BinaryWriter(File.Create(path)))
        {
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + count * 2);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            bw.Write(16); bw.Write((short)1); bw.Write((short)ch); bw.Write(rate);
            bw.Write(rate * ch * 2); bw.Write((short)(ch * 2)); bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(count * 2);
            for (int i = s0 * ch; i < s1 * ch && i < data.Length; i++)
                bw.Write((short)(Mathf.Clamp(data[i], -1f, 1f) * 32767f));
        }
    }
}
#endif
