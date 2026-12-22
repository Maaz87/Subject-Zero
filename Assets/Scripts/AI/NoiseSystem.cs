using UnityEngine;

/// <summary>
/// Sounds that enemies can hear (the Listener hunts only by these).
/// Anything calls NoiseSystem.Emit(position, loudness): walking 0.4, sprinting 1.0, crouching 0.1,
/// a door 0.6, a thrown decoy landing 0.9. Loudness 1 carries about Hear Radius metres (set on the listener).
/// </summary>
public static class NoiseSystem
{
    public static event System.Action<Vector3, float, bool> Heard;   // position, loudness, made by the player himself

    public static void Emit(Vector3 position, float loudness, bool byPlayer)
    {
        Heard?.Invoke(position, loudness, byPlayer);
    }
}
