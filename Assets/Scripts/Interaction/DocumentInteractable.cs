using UnityEngine;

/// <summary>
/// World interactable for documents using DocumentData ScriptableObject.
/// Implements IInteractable and IPromptOptions.
/// </summary>
public class DocumentInteractable : MonoBehaviour, IInteractable, IPromptOptions
{
    public DocumentData documentData;
    public string customPrompt = "Read";
    [Tooltip("Fires every time this document is read (scene things: unlock a drawer, set a StoryFlag...).")]
    public UnityEngine.Events.UnityEvent onRead;

    public string Prompt => string.IsNullOrEmpty(customPrompt) ? "Read" : customPrompt;
    public string ActionType => "read";
    public bool AlwaysShowWord => false;

    public void Interact(Interactor who)
    {
        if (documentData == null)
        {
            Debug.LogWarning("DocumentInteractable on " + gameObject.name + " has no DocumentData assigned!", this);
            return;
        }

        if (ReaderPanel.Instance != null)
        {
            ReaderPanel.Instance.Show(documentData);
            onRead?.Invoke();
        }
        else
        {
            Debug.LogWarning("ReaderPanel.Instance is null! Make sure GameSystems.prefab with ReaderPanel is present.", this);
        }
    }
}
