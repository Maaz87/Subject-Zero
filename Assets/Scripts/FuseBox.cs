using UnityEngine;

/// <summary>
/// The fuse box in the alcove. Without the fuse it shows "No fuse"; with it, "Insert fuse" for the first
/// time and then just the key. Inserting the fuse runs the PowerEvent.
/// </summary>
public class FuseBox : MonoBehaviour, IInteractable, IPromptOptions
{
    public PowerEvent power;

    bool HasFuse => GameState.Instance != null && GameState.Instance.HasFuse;
    bool Done => GameState.Instance != null && GameState.Instance.PowerRestored;

    public string Prompt => Done ? "" : (HasFuse ? "Insert fuse" : "No fuse");
    public string ActionType => HasFuse ? "fuse" : "nofuse";
    public bool AlwaysShowWord => !HasFuse;     // "No fuse" always shows its words

    public void Interact(Interactor who)
    {
        if (Done || !HasFuse || power == null) return;
        power.Restore();
    }
}
