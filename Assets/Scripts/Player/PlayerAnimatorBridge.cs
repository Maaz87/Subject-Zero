using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerMove))]
public class PlayerAnimatorBridge : MonoBehaviour
{
    public Animator animator;

    PlayerMove move;
    PlayerCrouch crouch;
    PlayerInputs inputs;
    readonly HashSet<int> animParams = new HashSet<int>();

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int SprintingId = Animator.StringToHash("IsSprinting");
    static readonly int CrouchingId = Animator.StringToHash("IsCrouching");
    static readonly int InteractId = Animator.StringToHash("Interact");
    static readonly int ReloadId = Animator.StringToHash("Reload");

    void Awake()
    {
        move = GetComponent<PlayerMove>();
        crouch = GetComponent<PlayerCrouch>();
        inputs = GetComponent<PlayerInputs>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            foreach (var p in animator.parameters)
                animParams.Add(p.nameHash);
        }
    }

    void Update()
    {
        if (animator == null) return;

        if (animParams.Contains(SpeedId))
            animator.SetFloat(SpeedId, move.Speed, 0.1f, Time.deltaTime);

        if (animParams.Contains(SprintingId))
            animator.SetBool(SprintingId, move.IsSprinting);

        if (crouch != null && animParams.Contains(CrouchingId))
            animator.SetBool(CrouchingId, crouch.IsCrouching);

        if (inputs != null)
        {
            if (inputs.InteractPressed && animParams.Contains(InteractId))
                animator.SetTrigger(InteractId);
            if (inputs.ReloadPressed && animParams.Contains(ReloadId))
                animator.SetTrigger(ReloadId);
        }
    }
}
