using UnityEngine;

public sealed class PlayerGameOverState : PlayerState
{
    public PlayerGameOverState(Player player) : base(player) { }

    public override void Enter()
    {
        rb.linearVelocity = Vector2.zero;
        player.playerInput.DeactivateInput();
        anim.speed = 0f;
        combat.enabled = false;
        player.enabled = false;
    }
}
