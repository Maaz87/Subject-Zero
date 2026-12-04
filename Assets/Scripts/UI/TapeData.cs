using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TapeData", menuName = "Subject-Zero/Tape Data")]
public class TapeData : ScriptableObject
{
    [System.Serializable]
    public struct SubtitleCue
    {
        public float startTime;
        public float duration;
        public string speaker;
        [TextArea] public string line;
    }

    public string id;
    public string tapeTitle;
    public AudioClip audioClip;
    public List<SubtitleCue> cues = new List<SubtitleCue>();
    public bool addToJournal = true;
}
