using UnityEngine;
using UnityEngine.Events;

// Hit points for anything that can be hurt. Shared by the player and the zombies.
// Other scripts listen to onDamaged / onDeath instead of checking health every frame.
public class Health : MonoBehaviour
{
    public float maxHealth = 100f;

    public UnityEvent onDamaged; // fired every time damage is taken
    public UnityEvent onDeath;   // fired once, when health reaches zero

    public float CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0f;

    void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return; // already dead: ignore extra hits so onDeath only fires once

        CurrentHealth = Mathf.Max(CurrentHealth - amount, 0f); // never below zero
        onDamaged.Invoke();

        if (IsDead) onDeath.Invoke();
    }
}
