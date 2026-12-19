using UnityEngine;
using UnityEngine.Events;

// Hit points for anything that can be hurt. Shared by the player and the zombies.
// Other scripts listen to onDamaged / onDeath instead of checking health every frame.
public class Health : MonoBehaviour
{
    public float maxHealth = 100f;

    [Header("Regeneration (player only; zombies keep 0)")]
    public float regenPerSecond = 0f;
    public float regenDelay = 5f;      // seconds without being hit before health starts to come back

    public UnityEvent onDamaged; // fired every time damage is taken
    public UnityEvent onDeath;   // fired once, when health reaches zero

    public float CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0f;

    float lastHitTime;

    void Awake()
    {
        CurrentHealth = maxHealth;
    }

    void Update()
    {
        if (regenPerSecond > 0f && !IsDead && Time.time > lastHitTime + regenDelay)
            Heal(regenPerSecond * Time.deltaTime);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return; // already dead: ignore extra hits so onDeath only fires once

        CurrentHealth = Mathf.Max(CurrentHealth - amount, 0f); // never below zero
        lastHitTime = Time.time;
        onDamaged.Invoke();

        if (IsDead) onDeath.Invoke();
    }

    public void Heal(float amount)
    {
        CurrentHealth = Mathf.Min(CurrentHealth + amount, maxHealth); // never above the maximum
    }

    // Used by WaveManager right after spawning, to make weaker and stronger zombies.
    public void SetMaxHealth(float amount)
    {
        maxHealth = amount;
        CurrentHealth = amount;
    }
}
