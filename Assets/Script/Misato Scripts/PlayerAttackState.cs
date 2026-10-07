using UnityEngine;

public class PlayerAttackState : PlayerState
{
    private static readonly int IsAttackingParameter = Animator.StringToHash("isAttacking");

    public PlayerAttackState(Player player) : base(player) { }

    public override void Enter()
    {
        base.Enter();
        anim.SetBool(IsAttackingParameter, true);
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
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
