using UnityEngine;
public class SceneStateCaller : MonoBehaviour
{
    public void TakeRecKey() { if (GameState.Instance != null) GameState.Instance.TakeRecKey(); }
    public void TakeFuse()   { if (GameState.Instance != null) GameState.Instance.TakeFuse(); }
    public void RaiseCorruption(float v) { if (CorruptionManager.Instance != null) CorruptionManager.Instance.Raise(v); }
}
