using UnityEngine;

/// <summary>
/// Makes a light wobble and drop out for a moment now and then (failing lamps, emergency light).
/// Put it on any Light. Call Kill() to turn the lamp off for good, for example when the emergency lamp dies.
/// </summary>
[RequireComponent(typeof(Light))]
public class LightFlicker : MonoBehaviour
{
    [Range(0f, 1f)] public float amount = 0.25f;     // how far the brightness wobbles (0 = steady)
    public float speed = 8f;                         // how fast it wobbles
    public float dropoutChance = 0.15f;              // chance per second of a short blackout
    public Vector2 dropoutLength = new Vector2(0.05f, 0.25f);

    Light lamp;
    float baseIntensity;
    float dropoutTimer;
    float seed;

    void Awake()
    {
        lamp = GetComponent<Light>();
        baseIntensity = lamp.intensity;
        seed = Random.value * 100f;
    }

    void OnEnable()
    {
        if (lamp != null) lamp.intensity = baseIntensity;
    }

    void Update()
    {
        if (dropoutTimer > 0f)
        {
            dropoutTimer -= Time.deltaTime;
            lamp.intensity = 0f;
            return;
        }

        if (Random.value < dropoutChance * Time.deltaTime)
            dropoutTimer = Random.Range(dropoutLength.x, dropoutLength.y);

        // Perlin noise sits mostly around 0.5, so stretch it to use the full 0..1 range
        float n = Mathf.Clamp01((Mathf.PerlinNoise(seed, Time.time * speed) - 0.25f) * 2f);
        lamp.intensity = baseIntensity * Mathf.Lerp(1f - amount, 1f, n);
    }

    /// <summary>Changes the brightness the flicker works around (for example when the power returns).</summary>
    public void SetBase(float intensity)
    {
        baseIntensity = intensity;
    }

    /// <summary>The lamp nearly dies: much dimmer, wobbling hard and dropping out often, but never dark for long.</summary>
    public void Fail(float brightness)
    {
        baseIntensity *= brightness;
        amount = 0.7f;
        dropoutChance = 0.9f;
    }

    /// <summary>Turns this lamp off permanently.</summary>
    public void Kill()
    {
        enabled = false;
        lamp.intensity = 0f;
    }
}