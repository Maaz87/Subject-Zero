using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// One corruption event (C-5, C-9...). Call Fire() from a trigger, a story flag or On Start.
/// It only happens if corruption is high enough, the required story flag is set, it has not happened
/// before in this game, and the 20-second cooldown between corruption events has passed.
/// Then On Fire runs (show the kitchen table, turn the photo face up...). Wire On Fire in the Inspector.
/// </summary>
public class CorruptionEvent : MonoBehaviour
{
    [Tooltip("Saved once it has happened, so it never repeats (e.g. c5_kitchen_table).")]
    public string eventId = "c_event";
    [Tooltip("Corruption value needed (0 to 100).")]
    public float minCorruption = 20f;
    [Tooltip("Optional story flag that must be set first (e.g. a2_8_read).")]
    public string requiredFlag = "";
    [Tooltip("Fire by itself when the scene starts.")]
    public bool fireOnStart;

    public UnityEvent onFire;
    [Tooltip("Runs at scene start if this event already happened earlier, so the world stays changed (the photo stays face up).")]
    public UnityEvent onAlreadyHappened;

    void Start()
    {
        if (GameState.Instance != null && GameState.Instance.IsCollected(eventId)) { onAlreadyHappened?.Invoke(); return; }
        if (fireOnStart) Fire();
    }

    public void Fire()
    {
        var gs = GameState.Instance;
        if (gs != null && gs.IsCollected(eventId)) return;
        if (!string.IsNullOrEmpty(requiredFlag) && !StoryFlag.IsSet(requiredFlag)) return;
        var cm = CorruptionManager.Instance;
        if (cm != null && cm.value < minCorruption) return;
        if (cm != null && !cm.CanFireEvent()) return;
        if (gs != null) gs.MarkCollected(eventId);
        onFire?.Invoke();
    }
}
