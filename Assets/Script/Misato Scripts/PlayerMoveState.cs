using UnityEngine;

public class PlayerMoveState : PlayerState
{
    public PlayerMoveState(Player player) : base(player) { }


    public override void Enter()
    {
        base.Enter();

        // Entering the move state always comes from a stop, where the idle state has
        // already shed the leftover speed. Nudge the body along instead of waiting for
        // the first physics tick, so a direction tap reacts immediately.
        player.MoveHorizontally(Player.InputDeadzone * player.facingDirection);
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
            player.ChangeState(player.jumpState);
        }

        else if (Mathf.Abs(MoveInput.x) < .1f)
        {
            player.ChangeState(player.idleState);
        }

        else
        {
            anim.SetBool("IsWalking", !RunPressed);
            anim.SetBool("isRunning", RunPressed);
        }

    }


    public override void FixedUpdate()
    {
        base.FixedUpdate();

        // Every frame, not only the first: the target keeps tracking the sprint button,
        // so toggling run mid-stride ramps between walk and run speed smoothly instead
        // of stepping the velocity by 3 units in a single physics tick.
        float speed = RunPressed ? player.runSpeed : player.walkSpeed;
        player.MoveHorizontally(speed * player.facingDirection);
    }


    public override void Exit()
    {
        base.Exit();

        anim.SetBool("IsWalking", false);
        anim.SetBool("isRunning", false);
    }
}
