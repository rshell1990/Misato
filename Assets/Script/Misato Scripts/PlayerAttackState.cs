using UnityEngine;

public class PlayerAttackState : PlayerState
{
    private static readonly int IsAttackingParameter = Animator.StringToHash("isAttacking");

    public PlayerAttackState(Player player) : base(player) { }

    public override void Enter()
    {
        base.Enter();
        anim.SetBool(IsAttackingParameter, true);
        // Kill horizontal drift without a hard velocity snap. Zeroing the velocity here
        // would make a run-in attack stop dead on the first frame; braking through the
        // shared acceleration model instead reads as the character planting their feet.
        player.MoveHorizontally(0f);
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();

        player.MoveHorizontally(0f);
    }

    public override void AttackAnimationFinished()
    {
        PlayerState nextState = Mathf.Abs(MoveInput.x) > Player.InputDeadzone
            ? player.moveState
            : player.idleState;

        player.ChangeState(nextState);
    }

    public override void Exit()
    {
        base.Exit();
        anim.SetBool(IsAttackingParameter, false);
    }
}
