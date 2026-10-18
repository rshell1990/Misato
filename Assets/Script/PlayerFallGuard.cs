using UnityEngine;

/// <summary>
/// Keeps the player from falling out of the world. If the character drops
/// below <see cref="fallLimitY"/>, it is returned to <see cref="safePoint"/>
/// (or its spawn position when no safe point is set) with gravity-neutral
/// velocity, so a missed jump costs a moment rather than the run.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerFallGuard : MonoBehaviour
{
    [Tooltip("Falling below this world Y sends the player back to the safe point.")]
    public float fallLimitY = -12f;

    [Tooltip("Where the player is returned to. Leave empty to reuse the start position.")]
    public Transform safePoint;

    [Tooltip("Vertical velocity kept when the player is recovered, so the fall reads as a catch.")]
    public float recoveryVerticalVelocity;

    [Tooltip("If true, damage the player instead of only repositioning them.")]
    public bool damageOnFall;

    [Tooltip("Health removed when damageOnFall is enabled.")]
    public int fallDamage = 1;

    private Rigidbody2D body;
    private Health health;
    private Vector2 spawnPoint;
    private bool hasSpawnPoint;

    /// <summary>True once the player has been recovered from a fall.</summary>
    public bool HasRecovered { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        spawnPoint = body.position;
        hasSpawnPoint = true;
    }

    private void FixedUpdate()
    {
        if (body.position.y >= fallLimitY)
            return;

        Recover();
    }

    /// <summary>Moves the player back to the safe point and zeroes the fall.</summary>
    public void Recover()
    {
        Vector2 destination = safePoint != null ? safePoint.position : spawnPoint;
        body.position = destination;
        body.linearVelocity = new Vector2(0f, recoveryVerticalVelocity);
        HasRecovered = true;

        if (damageOnFall && health != null)
            health.ChangeHealth(-Mathf.Abs(fallDamage));
    }
}
