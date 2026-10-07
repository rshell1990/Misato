using UnityEngine;

public class Enemy : MonoBehaviour
{
    public Animator anim;
    public Health health;

    [Header("Death FX")]
    [SerializeField] private GameObject[] deathParts;
    [SerializeField] private float spawnForce = 5;
    [SerializeField] private float torque = 5;
    [SerializeField] private float lifeTime = 2;

    private Health subscribedHealth;

    private void OnEnable()
    {
        if (health == null)
            health = GetComponent<Health>();

        if (health == null)
        {
            Debug.LogError("Enemy requires a Health component or an assigned Health reference.", this);
            enabled = false;
            return;
        }

        if (anim == null)
            anim = GetComponent<Animator>();

        if (anim == null)
            Debug.LogWarning("Enemy has no Animator; damage animations will not play.", this);

        subscribedHealth = health;
        subscribedHealth.OnDamaged += HandleDamage;
        subscribedHealth.OnDeath += HandleDeath;
    }

    private void OnDisable()
    {
        if (subscribedHealth == null)
            return;

        subscribedHealth.OnDamaged -= HandleDamage;
        subscribedHealth.OnDeath -= HandleDeath;
        subscribedHealth = null;
    }

    private void HandleDamage()
    {
        if (anim != null)
            anim.SetTrigger("isDamaged");
    }

    private void HandleDeath()
    {
        if (deathParts == null)
        {
            Debug.LogWarning("Enemy death parts are not configured; skipping death effects.", this);
        }
        else
        {
            foreach (GameObject prefab in deathParts)
                SpawnDeathPart(prefab);
        }

        Destroy(gameObject);
    }

    private void SpawnDeathPart(GameObject prefab)
    {
        if (prefab == null)
        {
            Debug.LogWarning("Enemy has a missing death part prefab; skipping.", this);
            return;
        }

        Quaternion rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
        GameObject part = Instantiate(prefab, transform.position, rotation);

        Rigidbody2D rb = part.GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            Debug.LogWarning($"Death part '{part.name}' has no Rigidbody2D; skipping.", this);
            Destroy(part);
            return;
        }

        Vector2 randomDirection = new Vector2(Random.Range(-1f, 1f), Random.Range(.5f, 1f)).normalized;
        rb.linearVelocity = randomDirection * spawnForce;
        rb.AddTorque(Random.Range(-torque, torque), ForceMode2D.Impulse);

        Destroy(part, lifeTime);
    }
}
