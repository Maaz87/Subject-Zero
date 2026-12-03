using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Puts the world back in the right state after Continue (or when entering a scene) by firing events
/// for the flags that are already true. Put one in each scene that has things tied to the flags.
/// Examples: When Has Rec Key > Records door Door.Unlock, and the key cube GameObject.SetActive (unticked).
///           When Power Restored > Treatment door Door.Unlock, and the HallLights GameObject.SetActive (ticked).
/// </summary>
public class ApplyOnLoad : MonoBehaviour
{
    public UnityEvent whenHasRecKey;
    public UnityEvent whenHasFuse;
    public UnityEvent whenPowerRestored;

    void Start()
    {
        var gs = GameState.Instance;
        if (gs == null) return;
        if (gs.HasRecKey) whenHasRecKey?.Invoke();
        if (gs.HasFuse) whenHasFuse?.Invoke();
        if (gs.PowerRestored) whenPowerRestored?.Invoke();
    }
}
