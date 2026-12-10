using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A persistent corruption change keyed to the value (C-13 door plates read 14 at 60, C-15 clocks stop
/// at 02:09 at 80). When the scene starts at or above Min Corruption, or the value reaches it while
/// the player is here, On Reached runs once (swap the plate, set the clock's Animator trigger).
/// Because the corruption value is saved, the world stays changed on every later visit.
/// </summary>
public class TierState : MonoBehaviour
{
    public float minCorruption = 60f;
    public UnityEvent onReached;
    bool done;

    void Start() { Check(); }
    void Update() { if (!done) Check(); }

    void Check()
    {
        var cm = CorruptionManager.Instance;
        if (cm == null || cm.value < minCorruption) return;
        done = true;
        onReached?.Invoke();
    }
}
