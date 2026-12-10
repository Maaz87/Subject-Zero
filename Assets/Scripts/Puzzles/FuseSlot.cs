using UnityEngine;

/// <summary>
/// One slot in the fuse box. Press E to put in the matching fuse (if the player has it).
/// The FusePuzzle checks the order. Fuse Visual is the fuse shown in the slot (hidden when empty).
/// </summary>
public class FuseSlot : MonoBehaviour, IInteractable, IPromptOptions
{
    public FusePuzzle puzzle;
    public string fuseId = "fuse_pump";
    public string label = "PUMP";
    public GameObject fuseVisual;

    public bool Filled { get; private set; }

    public string Prompt
    {
        get
        {
            if (FusePuzzle.IsSolved || Filled) return "";
            if (puzzle != null && puzzle.Tripped) return "";
            return FuseItem.Has(fuseId) ? "Insert " + label + " fuse" : label + ": empty";
        }
    }
    public string ActionType => "use";
    public bool AlwaysShowWord => !FuseItem.Has(fuseId);

    public void SetFilled(bool on)
    {
        Filled = on;
        if (fuseVisual != null) fuseVisual.SetActive(on);
    }

    public void Interact(Interactor who)
    {
        if (FusePuzzle.IsSolved || Filled || puzzle == null || puzzle.Tripped) return;
        if (!FuseItem.Has(fuseId)) return;
        puzzle.Insert(this);
    }
}
