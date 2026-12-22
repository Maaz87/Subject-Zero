using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Something opened with a number code (the nurses' station key cabinet).
/// Press E on it to open the keypad (CodePanel). When the right code is entered, On Unlocked fires:
/// wire the cabinet door animation and a StoryFlag.Set to it in the Inspector.
/// If the scene loads with the cabinet already open, call MarkUnlocked() from the StoryFlag's On Load.
/// </summary>
public class CodeLock : MonoBehaviour, IInteractable, IPromptOptions
{
    public string code = "0302";
    public string prompt = "Use keypad";
    public UnityEvent onUnlocked;

    bool unlocked;

    public string Prompt => unlocked ? "" : prompt;
    public string ActionType => "keypad";
    public bool AlwaysShowWord => true;

    public void Interact(Interactor who)
    {
        if (unlocked) return;
        if (CodePanel.Instance != null) CodePanel.Instance.Open(this);
        else Debug.LogWarning("CodeLock: there is no CodePanel in this scene.");
    }

    /// <summary>Called by the CodePanel when the right code is entered.</summary>
    public void Unlock()
    {
        if (unlocked) return;
        unlocked = true;
        onUnlocked?.Invoke();
    }

    /// <summary>Already open (after Continue): no events, no prompt.</summary>
    public void MarkUnlocked()
    {
        unlocked = true;
    }
}
