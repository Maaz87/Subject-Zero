using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Fires On Arrive when this scene was entered through a no-fade crossing with a matching tag
/// (SceneLoader.ArrivedVia, for example "hub_shutter"). Wire the reaction in the Inspector:
/// the Ward's inside shutter plays its Slam clip and sound, so it crashes down behind the player.
/// </summary>
public class ArrivalCue : MonoBehaviour
{
    public string arrivalTag = "hub_shutter";
    public UnityEvent onArrive;

    void Start()
    {
        if (SceneLoader.ArrivedVia == arrivalTag) onArrive?.Invoke();
    }
}
