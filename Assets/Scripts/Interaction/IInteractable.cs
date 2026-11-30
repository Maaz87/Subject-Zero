/// <summary>
/// Anything the player can look at and press E on (keys, doors, drawers, the fuse box...).
/// Prompt is what the screen shows; return "" to show nothing.
/// It can change with state, e.g. "Locked" without the key and "Unlock" with it.
/// </summary>
public interface IInteractable
{
    string Prompt { get; }
    void Interact(Interactor who);
}
