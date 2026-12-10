using UnityEngine;

/// <summary>
/// Raises the hidden corruption value once in the whole game (not on every visit or every read).
/// Put it on the object whose event should raise corruption (a tape, a document, a story flag),
/// give it a unique Id, then call Raise() from that object's Inspector event.
/// </summary>
public class CorruptionRaise : MonoBehaviour
{
    public string id = "c_raise";
    public float amount = 5f;

    public void Raise()
    {
        var gs = GameState.Instance;
        if (gs != null)
        {
            if (gs.IsCollected(id)) return;
            gs.MarkCollected(id);
        }
        if (CorruptionManager.Instance != null) CorruptionManager.Instance.Raise(amount);
    }
}
