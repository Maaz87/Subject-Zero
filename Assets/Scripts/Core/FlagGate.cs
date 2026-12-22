using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Opens once every flag in Required Flags is set (for example the five Act 3 discoveries before the CCTV).
/// Call Check() from each StoryFlag's When Set; it also checks itself when the scene starts.
/// Wire On Open in the Inspector (unlock a door, enable a monitor...).
/// </summary>
public class FlagGate : MonoBehaviour
{
    public string[] requiredFlags;
    public UnityEvent onOpen;

    bool open;

    void Start() { Check(); }

    public void Check()
    {
        if (open) return;
        foreach (var f in requiredFlags) if (!StoryFlag.IsSet(f)) return;
        open = true;
        onOpen?.Invoke();
    }
}
