using UnityEngine;

/// <summary>
/// Makes the Warden talk: every few seconds he says one of his lines, never the same one twice in a row.
/// Put it on the Warden with a 3D AudioSource. It only runs while the Warden is active,
/// so he stays silent until PowerEvent switches him on. It does not change WardenAI.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class WardenVoice : MonoBehaviour
{
    public AudioClip[] lines;
    public Vector2 secondsBetween = new Vector2(7f, 14f);
    public float firstLineDelay = 1.5f;      // the first line comes soon after he appears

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
