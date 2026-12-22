using UnityEngine;

/// <summary>The three difficulties. The number matches the Settings menu buttons (0, 1, 2).</summary>
public enum DifficultyLevel { Easy, Normal, Hard }

/// <summary>
/// Reads the difficulty the player chose in the Settings menu (saved by SubjectZeroSettings).
/// Static, so it needs no object. Difficulty changes enemies and resources only, never the story.
/// Which enemies appear on which difficulty is set per object with a DifficultyGate.
/// </summary>
public static class Difficulty
{
    public static DifficultyLevel Current
    {
        get { return (DifficultyLevel)Mathf.Clamp(SubjectZeroSettings.Difficulty, 0, 2); }
    }

    /// <summary>The Warden walks and runs this much faster (Hard) or slower (Easy).</summary>
    public static float WardenSpeedMultiplier
    {
        get
        {
            if (Current == DifficultyLevel.Easy) return 0.8f;
            if (Current == DifficultyLevel.Hard) return 1.25f;
            return 1f;
        }
    }

    /// <summary>The Warden notices the beam from this much further (Hard) or closer (Easy).</summary>
    public static float WardenSightMultiplier
    {
        get
        {
            if (Current == DifficultyLevel.Easy) return 0.75f;
            if (Current == DifficultyLevel.Hard) return 1.3f;
            return 1f;
        }
    }
}
