using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// One story fact that has to stay true after a scene change or Continue (for example "ward_open").
/// Put it on any object in a scene and give it a Flag Id.
/// - Call Set() from an Inspector event when the fact happens. It is remembered in GameState (and saved
///   at the next checkpoint), and When Set fires.
/// - When the scene starts and the flag was already set earlier, When Set fires again, so the world
///   looks the same as when the player left it (doors unlocked, chains gone...).
/// Wire When Set in the Inspector.
/// </summary>
public class StoryFlag : MonoBehaviour
{
    public string flagId = "ward_open";
    public UnityEvent whenSet;

    void Start()
    {
        if (IsSet(flagId)) whenSet?.Invoke();
    }

    public void Set()
    {
        if (GameState.Instance != null) GameState.Instance.MarkCollected(flagId);
        whenSet?.Invoke();
    }

    public static bool IsSet(string id)
    {
        return GameState.Instance != null && GameState.Instance.IsCollected(id);
    }
}
