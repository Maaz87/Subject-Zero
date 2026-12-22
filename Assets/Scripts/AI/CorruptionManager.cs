using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

/// <summary>
/// The hidden corruption value (0 to 100). Story discoveries raise it. It drives a post-processing Volume
/// (vignette, colour change) and reports the tier (1 to 5) so events can react.
/// Put ONE on an empty object called CorruptionManager.
/// Events never fire more often than once per cooldown (CanFireEvent), so it never becomes a scare generator.
/// Other scripts raise it by calling Raise() from an Inspector event, for example
/// ReadableInteractable > On First Read > CorruptionManager.Raise (10).
/// </summary>
public class CorruptionManager : MonoBehaviour
{
    public static CorruptionManager Instance { get; private set; }

    [Range(0f, 100f)] public float value;
    public float[] tierThresholds = { 20f, 40f, 60f, 80f };

    [Header("Look")]
    public Volume corruptionVolume;              // a URP Volume with Vignette and/or Color Adjustments
    public float maxVolumeWeight = 0.6f;
    public float smoothing = 1.5f;
    [Tooltip("How strong the look is (up) for a corruption value from 0 to 100 (across, as 0 to 1). Gentle early on, extreme only near the end.")]
    public AnimationCurve look = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, 0.12f), new Keyframe(0.5f, 0.3f), new Keyframe(0.8f, 0.7f), new Keyframe(1f, 1f));

    [Header("Events")]
    public float eventCooldown = 20f;
    public UnityEvent<int> onTierChanged;        // 1 to 5

    public int Tier { get; private set; } = 1;

    float shown;
    float lastEventTime = -999f;

    void Awake()
    {
        Instance = this;
        Tier = ComputeTier();
    }

    public void Raise(float amount)
    {
        value = Mathf.Clamp(value + amount, 0f, 100f);
        UpdateTier();
    }

    public void SetValue(float v)
    {
        value = Mathf.Clamp(v, 0f, 100f);
        UpdateTier();
    }

    /// <summary>Returns true if enough time has passed since the last corruption event, and starts the cooldown.</summary>
    public bool CanFireEvent()
    {
        if (Time.time - lastEventTime < eventCooldown) return false;
        lastEventTime = Time.time;
        return true;
    }

    int ComputeTier()
    {
        int tier = 1;
        for (int i = 0; i < tierThresholds.Length; i++)
            if (value >= tierThresholds[i]) tier = i + 2;
        return tier;
    }

    void UpdateTier()
    {
        int t = ComputeTier();
        if (t == Tier) return;
        Tier = t;
        onTierChanged?.Invoke(Tier);
    }

    void Update()
    {
        shown = Mathf.Lerp(shown, value / 100f, Time.deltaTime * smoothing);
        if (corruptionVolume != null) corruptionVolume.weight = Mathf.Clamp01(look.Evaluate(shown)) * maxVolumeWeight;
    }
}
