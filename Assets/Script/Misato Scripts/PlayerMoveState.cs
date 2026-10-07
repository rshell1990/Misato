using UnityEngine;

public class PlayerMoveState : PlayerState
{
    public PlayerMoveState(Player player) : base(player) { }


    public override void Enter()
    {
        base.Enter();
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

        float speed = RunPressed ? player.runSpeed : player.walkSpeed;
        rb.linearVelocity = new Vector2(speed * player.facingDirection, rb.linearVelocity.y);
    }


    public override void Exit()
    {
        base.Exit();

        anim.SetBool("IsWalking", false);
        anim.SetBool("isRunning", false);
    }
}
