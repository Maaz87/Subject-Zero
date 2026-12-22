using UnityEngine;

/// <summary>
/// Put this on an enemy or a pickup and tick the difficulties it appears on.
/// If the current difficulty is not ticked, the object switches itself off the first time it wakes up.
/// Design rule: Easy = The Other only, Normal = the Warden and The Other, Hard = all four enemies.
/// Example: on the Warden untick "On Easy". On a spare battery untick "On Hard".
/// It also works on objects that start switched off (like the Warden before the fuse):
/// the check happens when they are first switched on.
/// </summary>
public class DifficultyGate : MonoBehaviour
{
    public bool onEasy = true;
    public bool onNormal = true;
    public bool onHard = true;

    void Awake()
    {
        if (!IsAllowed()) gameObject.SetActive(false);
    }

    public bool IsAllowed()
    {
        DifficultyLevel level = Difficulty.Current;
        if (level == DifficultyLevel.Easy) return onEasy;
        if (level == DifficultyLevel.Hard) return onHard;
        return onNormal;
    }
}
