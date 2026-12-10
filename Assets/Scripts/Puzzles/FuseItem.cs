using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A fuse the player can pick up (Act 2 basement fuse box). Give it the same Fuse Id as its slot.
/// Taking it is remembered in GameState, so it stays taken after a scene change or Continue.
/// </summary>
public class FuseItem : MonoBehaviour, IInteractable, IPromptOptions
{
    public string fuseId = "fuse_pump";
    public string label = "PUMP";
    public UnityEvent onTaken;

    public string Prompt => "Take " + label + " fuse";
    public string ActionType => "take";
    public bool AlwaysShowWord => false;

    public static bool Has(string id) => GameState.Instance != null && GameState.Instance.IsCollected(id);

    void Start()
    {
        if (Has(fuseId) || FusePuzzle.IsSolved) gameObject.SetActive(false);
    }

    public void Interact(Interactor who)
    {
        if (GameState.Instance != null) GameState.Instance.MarkCollected(fuseId);
        onTaken?.Invoke();
        gameObject.SetActive(false);
    }
}
