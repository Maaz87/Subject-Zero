using UnityEngine;

/// <summary>
/// A way into another scene: either an interactable (press E at it) or a trigger the player walks into.
/// Put it on a door, the Ward shutter, a stairwell... Set the scene name and the id of the SpawnPoint to arrive at.
/// Call Unlock() to open a locked exit (from an Inspector event).
/// </summary>
public class SceneExit : MonoBehaviour, IInteractable, IPromptOptions
{
    public string sceneName = "Ward";
    public string spawnId = "start";
    public bool walkInTrigger = false;          // true: needs a collider with Is Trigger ticked
    public bool locked = false;
    public string lockedPrompt = "Locked";
    public string openPrompt = "Go through";
    [Tooltip("Fires just before the scene changes (for example: set a StoryFlag).")]
    public UnityEngine.Events.UnityEvent onGo;

    public string Prompt => walkInTrigger ? "" : (locked ? lockedPrompt : openPrompt);
    public string ActionType => locked ? "locked" : "exit";
    public bool AlwaysShowWord => locked;

    public void Unlock() { locked = false; }

    public void Interact(Interactor who)
    {
        if (walkInTrigger || locked) return;
        Go();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!walkInTrigger || locked) return;
        if (other.GetComponentInParent<PlayerMove>() == null) return;
        Go();
    }

    void Go()
    {
        onGo?.Invoke();
        if (SceneLoader.Instance != null) SceneLoader.Instance.Load(sceneName, spawnId);
        else Debug.LogWarning("SceneExit: no SceneLoader. Is the GameSystems prefab in Assets/Resources?");
    }
}
