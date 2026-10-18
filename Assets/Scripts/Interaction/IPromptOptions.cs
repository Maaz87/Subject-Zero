/// <summary>
/// Optional second interface for an interactable that wants control over how its prompt is shown.
/// ActionType groups interactions for "teach once": the first few times a kind of action is used the
/// prompt shows the word ("[E]  Open"); after that only the key ("[E]").
/// AlwaysShowWord keeps the word on screen for states where the key alone would mislead (Locked, Hold).
/// Interactables that don't implement it are treated as: type = their prompt text, word taught twice.
/// </summary>
public interface IPromptOptions
{
    string ActionType { get; }
    bool AlwaysShowWord { get; }
}
