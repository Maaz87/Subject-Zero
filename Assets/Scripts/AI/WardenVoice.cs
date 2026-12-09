using UnityEngine;

/// <summary>
/// Makes the Warden talk: every few seconds he says one of his lines, never the same one twice in a row.
/// Put it on the Warden with a 3D AudioSource. Everything is set in the Inspector:
///   the clips (Lines), the pause between lines, the first-line delay, and on the AudioSource
///   the volume, 3D distance and mixer. Untick this component to keep him silent; the PowerEvent's
///   On Restored list ticks it (WardenVoice.enabled = true) when the fuse goes in.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class WardenVoice : MonoBehaviour
{
    [Tooltip("The Warden's voice clips. Drag clips in or out here.")]
    public AudioClip[] lines;
    [Tooltip("Random pause between lines, in seconds (min, max).")]
    public Vector2 secondsBetween = new Vector2(7f, 14f);
    [Tooltip("Seconds from switching on to his first line.")]
    public float firstLineDelay = 1.5f;

    AudioSource source;
    float timer;
    int last = -1;

    void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    void OnEnable()
    {
        timer = firstLineDelay;
    }

    void Update()
    {
        if (lines == null || lines.Length == 0 || source == null) return;
        if (source.isPlaying) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        int i = Random.Range(0, lines.Length);
        if (lines.Length > 1 && i == last) i = (i + 1) % lines.Length;
        last = i;
        source.PlayOneShot(lines[i]);
        timer = Random.Range(secondsBetween.x, secondsBetween.y);
    }
}
