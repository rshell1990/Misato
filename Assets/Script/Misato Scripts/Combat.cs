using UnityEngine;

/// <summary>
/// Handles melee attack execution: hit detection, damage application,
/// cooldown tracking and hit effect playback.
/// </summary>
public class Combat : MonoBehaviour
{
    private static readonly int HitTrigger = Animator.StringToHash("Hit");

    [Header("Attack Settings")]
    public int damage;
    public float attackRadius = .5f;
    public float attackCooldown = 1.5f;
    public Transform attackPoint;
    public LayerMask enemyLayer;
    public Animator hitFX;

    public Player player;

    public bool CanAttack => Time.time >= nextAttackTime;
    private float nextAttackTime;

    /// <summary>Bridge for the attack animation event; forwards to the player's state machine.</summary>
    public void AttackAnimationFinished()
    {
        if (player != null)
            player.AttackAnimationFinished();
    }

    public void Attack()
    {
        if (!CanAttack || attackPoint == null)
            return;

        nextAttackTime = Time.time + attackCooldown;

        Collider2D enemy = Physics2D.OverlapCircle(attackPoint.position, attackRadius, enemyLayer);
        if (enemy == null)
            return;

        PlayHitFX();
        ApplyDamage(enemy);
    }

    private void PlayHitFX()
    {
        if (hitFX != null)
            hitFX.Play(HitTrigger);
    }

    private void ApplyDamage(Collider2D enemy)
    {
        Health target = enemy.GetComponent<Health>();
        if (target != null)
            target.ChangeHealth(-damage);
        else
            Debug.LogWarning($"{enemy.name} is on the enemy layer but has no Health component.", this);
    }
}
