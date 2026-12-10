using UnityEngine;

public class DifficultyGate : MonoBehaviour
{
    public enum DifficultyLevel { Easy, Normal, Nightmare }

    public static DifficultyGate Instance { get; private set; }

    [Header("Difficulty Settings")]
    public DifficultyLevel currentDifficulty = DifficultyLevel.Normal;

    [Header("Optional Object Gating")]
    [Tooltip("If checked, this GameObject is only active on Nightmare difficulty.")]
    public bool enableOnlyOnNightmare = false;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        // Use the difficulty chosen in Settings (0 Easy, 1 Normal, 2 Hard = Nightmare).
        currentDifficulty = (DifficultyLevel)Mathf.Clamp(SubjectZeroSettings.Difficulty, 0, 2);
    }

    private void Start()
    {
        if (enableOnlyOnNightmare && currentDifficulty != DifficultyLevel.Nightmare)
        {
            gameObject.SetActive(false);
            return;
        }

        ApplyMultipliers();
    }

    public void SetDifficulty(int index)
    {
        currentDifficulty = (DifficultyLevel)Mathf.Clamp(index, 0, 2);
        ApplyMultipliers();
    }

    public float GetWardenSpeedMultiplier() =>
        currentDifficulty == DifficultyLevel.Easy ? 0.8f :
        currentDifficulty == DifficultyLevel.Nightmare ? 1.25f : 1.0f;

    public float GetWardenSightMultiplier() =>
        currentDifficulty == DifficultyLevel.Easy ? 0.75f :
        currentDifficulty == DifficultyLevel.Nightmare ? 1.3f : 1.0f;

    public float GetCorruptionRateMultiplier() =>
        currentDifficulty == DifficultyLevel.Easy ? 0.7f :
        currentDifficulty == DifficultyLevel.Nightmare ? 1.4f : 1.0f;

        public void ApplyMultipliers()
    {
        var warden = FindFirstObjectByType<WardenAI>();
        if (warden == null) return;

        float speedMult = GetWardenSpeedMultiplier();
        warden.patrolSpeed *= speedMult;

        var agent = warden.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null)
            agent.speed *= speedMult;
    }

}
