using UnityEngine;

public class PlayerIdleState : PlayerState
{


    public PlayerIdleState(Player player) : base(player) { }

    public override void Enter()
    {
        anim.SetBool("isIdle", true);
        // Horizontal velocity is deliberately left untouched here: PlayerMoveState
        // and this state both ramp speed through Player.MoveHorizontally, so momentum
        // bleeds off at the deceleration rate instead of snapping to a halt. That
        // keeps stops and direction changes fluid rather than abrupt.
    }


    public override void Update()
    {
        base.Update();

        if (AttackPressed)
        {
            if (combat.CanAttack)
            {
                player.ConsumeAttackPress();
                player.ChangeState(player.attackState);
            }
        }

        else if (JumpPressed)
        {
            JumpPressed = false;
            player.ChangeState(player.jumpState);
        }
        else if (Mathf.Abs(MoveInput.x) > .1f)
        {
            player.ChangeState(player.moveState);
        }
    }


    public override void FixedUpdate()
    {
        base.FixedUpdate();

        // No directional intent: bleed the residual horizontal speed off through the
        // same acceleration model the move state uses. Doing it on the physics tick
        // (rather than in Update) keeps the stop frame-rate independent and in sync
        // with how the move state builds speed, so starting and stopping feel alike.
        if (Mathf.Abs(MoveInput.x) <= Player.InputDeadzone)
            player.MoveHorizontally(0f);
    }

    public override void Exit()
    {
        anim.SetBool("isIdle", false);
    }
}
