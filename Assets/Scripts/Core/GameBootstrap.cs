using UnityEngine;

/// <summary>
/// Creates the persistent GameSystems prefab once when the game starts, in any scene.
/// Not attached to anything. The prefab must be named exactly "GameSystems" and sit in a Resources folder.
/// Do NOT also leave a GameSystems object inside a scene, or you will get two.
/// </summary>
public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        var prefab = Resources.Load<GameObject>("GameSystems");
        if (prefab == null) return;
        var go = Object.Instantiate(prefab);
        go.name = "GameSystems";
        Object.DontDestroyOnLoad(go);
    }
}
