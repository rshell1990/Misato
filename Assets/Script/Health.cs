using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public event Action OnDamaged;
    public event Action OnHealed;
    public event Action OnDeath;

    public int health;
    public int maxHealth;

    /// <summary>If true, the entity starts with maxHealth instead of the Inspector-set health value.</summary>
    public bool startAtMaxHealth = true;

    private bool isDead;

    private void Start()
    {
        if (startAtMaxHealth)
            health = maxHealth;

        isDead = health <= 0;
    }

    public void ChangeHealth(int amount)
    {
        if (isDead || amount == 0)
            return;

        int previous = health;
        health = Mathf.Clamp(health + amount, 0, maxHealth);

        if (health == 0)
        {
            isDead = true;
            OnDeath?.Invoke();
        }
        else if (health < previous)
        {
            OnDamaged?.Invoke();
        }
        else if (health > previous)
        {
            OnHealed?.Invoke();
        }
    }
}
