using UnityEngine;

/// Copies the bool parameters of one Animator (the figure's root controller, which its AI drives)
/// to a second Animator (the rigged body model inside it), so the body's walk/run/idle clips follow
/// the same state. Logic only: every pose comes from Animation clips on the two Animator Controllers.
public class AnimatorMirror : MonoBehaviour
{
    public Animator source;       // root controller set by the AI (Walking, Running ...)
    public Animator target;       // humanoid controller on the body model
    public string[] bools = { "Walking", "Running" };

    int[] ids;
    bool[] ok;

    void Start()
    {
        ids = new int[bools.Length]; ok = new bool[bools.Length];
        for (int i = 0; i < bools.Length; i++)
        {
            ids[i] = Animator.StringToHash(bools[i]);
            ok[i] = source != null && target != null && HasBool(source, ids[i]) && HasBool(target, ids[i]);
        }
    }

    void LateUpdate()
    {
        if (ids == null || source == null || target == null || !source.isActiveAndEnabled || !target.isActiveAndEnabled) return;
        for (int i = 0; i < ids.Length; i++)
            if (ok[i]) target.SetBool(ids[i], source.GetBool(ids[i]));
    }

    static bool HasBool(Animator a, int id)
    {
        foreach (var p in a.parameters) if (p.nameHash == id && p.type == AnimatorControllerParameterType.Bool) return true;
        return false;
    }
}
