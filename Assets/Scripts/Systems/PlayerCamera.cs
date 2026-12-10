using UnityEngine;

/// <summary>
/// The player's own camera (the "Main Camera" inside the Player prefab is untagged, so Camera.main is empty).
/// Use PlayerCamera.Get() instead of Camera.main.
/// </summary>
public static class PlayerCamera
{
    static Camera cached;

    public static Camera Get()
    {
        if (cached != null && cached.isActiveAndEnabled) return cached;
        var inter = Object.FindFirstObjectByType<Interactor>();
        if (inter != null) cached = inter.GetComponentInChildren<Camera>();
        if (cached == null) cached = Camera.main;
        return cached;
    }
}
