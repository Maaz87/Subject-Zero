using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The one place that remembers what has happened: the REC. key, the fuse, and whether power is back.
/// Put ONE of these on an empty object called GameState. Other scripts find it through GameState.Instance.
/// Hook the events in the Inspector (for example On Rec Key Taken > Records door Door.Unlock).
/// </summary>
public class GameState : MonoBehaviour
{
    public static GameState Instance { get; private set; }

    public bool HasRecKey;
    public bool HasFuse;
    public bool PowerRestored;

    [Tooltip("Ids of one-off pickups already taken (batteries, flashlight). Saved, so they don't come back on Continue.")]
    public List<string> collected = new List<string>();

    public bool IsCollected(string id) { return !string.IsNullOrEmpty(id) && collected.Contains(id); }
    public void MarkCollected(string id) { if (!string.IsNullOrEmpty(id) && !collected.Contains(id)) collected.Add(id); }

    public UnityEvent onRecKeyTaken;
    public UnityEvent onFuseTaken;

    void Awake()
    {
        Instance = this;
    }

    // Call these from an InteractableEvent's On Interact list.
    public void TakeRecKey()
    {
        if (HasRecKey) return;
        HasRecKey = true;
        onRecKeyTaken?.Invoke();
    }

    public void TakeFuse()
    {
        if (HasFuse) return;
        HasFuse = true;
        onFuseTaken?.Invoke();
    }

    public void MarkPowerRestored()
    {
        PowerRestored = true;
    }
}
