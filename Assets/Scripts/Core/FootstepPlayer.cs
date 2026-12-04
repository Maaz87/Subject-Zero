using UnityEngine;

/// <summary>
/// Footstep sounds. Best use: add an Animation Event at each foot-contact frame of the walk and sprint clips
/// that calls PlayFootstep(), so the sound is tied to the animation. Until those clips exist, leave
/// Timer Fallback on and it plays a step every few meters walked.
/// Put it on the Player root, with an AudioSource and a few clips.
/// </summary>
public class FootstepPlayer : MonoBehaviour
{
    public AudioSource source;
    public AudioClip[] clips;
    [Range(0f, 1f)] public float volume = 0.6f;
    public float minInterval = 0.2f;

    [Header("Until animation events exist")]
    public bool timerFallback = true;
    public float strideLength = 0.8f;            // meters between steps

    PlayerMove move;
    float distance, lastTime;

    void Awake()
{
    move = GetComponent<PlayerMove>();
    if (source == null) source = GetComponent<AudioSource>();
    AudioListener.pause = false;
}


    void Update()
    {
        if (!timerFallback || move == null || !move.IsGrounded) return;
        distance += move.Speed * Time.deltaTime;
        if (distance >= strideLength)
        {
            distance = 0f;
            PlayFootstep();
        }
    }

    public void PlayFootstep()
    {
        if (source == null || clips == null || clips.Length == 0) return;
        if (Time.time - lastTime < minInterval) return;
        lastTime = Time.time;
        source.pitch = Random.Range(0.92f, 1.08f);
        source.PlayOneShot(clips[Random.Range(0, clips.Length)], volume);
    }
}
