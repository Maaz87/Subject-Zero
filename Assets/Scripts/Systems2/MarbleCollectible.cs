using UnityEngine;

/// <summary>
/// One of the twelve Lost Marbles. E takes it; it is remembered as a story flag (saved with the game) and in the
/// profile (the Extras screen). The glint is an Animation clip on the marble's Animator.
/// </summary>
public class MarbleCollectible : MonoBehaviour, IInteractable, IPromptOptions
{
    [Range(1, Marbles.Total)] public int number = 1;
    public AudioClip pickupSound;

    public string Id => Marbles.Id(number);
    public string Prompt => "Take marble";
    public string ActionType => "take";
    public bool AlwaysShowWord => false;

    public static event System.Action<MarbleCollectible, int> Taken;   // (marble, found so far)

    void Start()
    {
        if (StoryFlag.IsSet(Id)) gameObject.SetActive(false);
    }

    public void Interact(Interactor who)
    {
        if (GameState.Instance != null) GameState.Instance.MarkCollected(Id);
        if (!Profile.Data.marbles.Contains(Id)) { Profile.Data.marbles.Add(Id); Profile.Save(); }
        if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position, 0.7f);
        Taken?.Invoke(this, Marbles.Found(WorldState.Capture()));
        gameObject.SetActive(false);
    }
}
