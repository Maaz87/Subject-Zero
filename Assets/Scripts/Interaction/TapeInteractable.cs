using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Interactable for audio tape recorders / cassette tapes. Implements IInteractable and IPromptOptions.
/// </summary>
public class TapeInteractable : MonoBehaviour, IInteractable, IPromptOptions
{
    [Header("Tape Data")]
    public TapeData tapeData;

    [Header("Events")]
    public UnityEvent onFirstPlayed;

    private bool hasPlayedBefore = false;

    public string Prompt => hasPlayedBefore ? "Play Tape" : "Play Tape";

    public string ActionType => "play";

    public bool AlwaysShowWord => false;

    public void Interact(Interactor who)
    {
        if (tapeData == null) return;

        if (SubtitleDisplay.Instance != null)
        {
            SubtitleDisplay.Instance.PlayTape(tapeData);
        }

        if (!hasPlayedBefore)
        {
            hasPlayedBefore = true;
            onFirstPlayed?.Invoke();
        }
    }
}
