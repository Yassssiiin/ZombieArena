using UnityEngine;

// Medkit dropped by some zombies: spins, bobs up and down, and heals the player who walks into it.
// It is on the "Ignore Raycast" layer so bullets fly through it.
public class HealthPickup : MonoBehaviour
{
    public float healAmount = 30f;
    public float lifetime = 20f;       // seconds before it disappears
    public AudioClip pickupSound;

    Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        transform.Rotate(0f, 90f * Time.deltaTime, 0f); // a quarter turn per second
        transform.position = startPosition + Vector3.up * 0.1f * Mathf.Sin(Time.time * 3f);
    }

    // Stay (not Enter), so a player who gets hurt while standing on it still picks it up.
    void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        Health health = other.GetComponent<Health>();
        if (health.IsDead || health.CurrentHealth >= health.maxHealth) return; // full health: leave it for later

        health.Heal(healAmount);
        AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        Destroy(gameObject);
    }
}
