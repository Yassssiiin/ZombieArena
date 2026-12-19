using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// The boss's two special attacks.
// Slam: it hits the ground and a ring of light races outwards. Jump over the ring, or it hurts.
// Charge: when the player is far away it growls and runs at them for a moment.
// Below half health the boss gets angry: faster, and every slam is a double one.
// Walking and normal hits still come from ZombieAI.cs on the same object.
public class BossSlam : MonoBehaviour
{
    public float slamCooldown = 7f;
    public float slamDamage = 40f;
    public float ringSpeed = 9f;        // metres per second
    public float ringMaxRadius = 14f;
    public float jumpClearance = 0.4f;  // feet this high above the floor = the ring passes below
    public LineRenderer ring;

    [Header("Charge")]
    public float chargeCooldown = 9f;
    public float chargeTime = 1.5f;     // seconds
    public float chargeSpeedUp = 2f;    // times the normal speed
    public float chargeMinDistance = 6f;

    public AudioClip slamSound;

    const int RingPoints = 48;

    Transform player;
    Health playerHealth;
    Health health;
    NavMeshAgent agent;
    float nextChargeTime;
    float nextSlamTime;
    bool angry;

    void Start()
    {
        player = GameObject.FindWithTag("Player").transform;
        playerHealth = player.GetComponent<Health>();
        health = GetComponent<Health>();
        agent = GetComponent<NavMeshAgent>();
        nextChargeTime = Time.time + chargeCooldown;
        ring.enabled = false;
        ring.positionCount = RingPoints;
        nextSlamTime = Time.time + slamCooldown;
    }

    void Update()
    {
        if (health.IsDead) return;

        if (!angry && health.CurrentHealth < health.maxHealth * 0.5f)
        {
            angry = true;
            slamCooldown *= 0.75f;
            agent.speed *= 1.5f;
        }

        float distance = Vector3.Distance(transform.position, player.position);
        if (Time.time >= nextChargeTime && distance > chargeMinDistance)
        {
            nextChargeTime = Time.time + chargeCooldown;
            StartCoroutine(Charge());
        }
        if (Time.time >= nextSlamTime && distance < ringMaxRadius)
        {
            nextSlamTime = Time.time + slamCooldown;
            StartCoroutine(SlamAttack());
        }
    }

    IEnumerator Charge()
    {
        ZombieEffects effects = GetComponent<ZombieEffects>();
        effects.audioSource.PlayOneShot(effects.groans[0]); // the growl is the warning
        agent.speed *= chargeSpeedUp;
        yield return new WaitForSeconds(chargeTime);
        agent.speed /= chargeSpeedUp;
    }

    // One slam, or two in a row when angry.
    IEnumerator SlamAttack()
    {
        yield return Slam();
        if (angry) yield return Slam();
    }

    IEnumerator Slam()
    {
        // Warning first: the arm swing gives the player half a second to react.
        GetComponentInChildren<Animator>().SetTrigger("Attack");
        yield return new WaitForSeconds(0.5f);
        if (health.IsDead) yield break;

        AudioSource.PlayClipAtPoint(slamSound, transform.position);
        Vector3 center = transform.position;
        bool passedPlayer = false;
        ring.enabled = true;

        for (float radius = 1f; radius < ringMaxRadius; radius += ringSpeed * Time.deltaTime)
        {
            DrawRing(center, radius);

            // The moment the ring reaches the player, check once if they are in the air.
            Vector3 toPlayer = player.position - center;
            float feetHeight = toPlayer.y;
            toPlayer.y = 0f;
            if (!passedPlayer && radius >= toPlayer.magnitude)
            {
                passedPlayer = true;
                if (feetHeight < jumpClearance) playerHealth.TakeDamage(slamDamage);
            }
            yield return null;
        }
        ring.enabled = false;
    }

    // A circle made of points: x = r * cos(angle), z = r * sin(angle).
    void DrawRing(Vector3 center, float radius)
    {
        for (int i = 0; i < RingPoints; i++)
        {
            float angle = i * 2f * Mathf.PI / RingPoints;
            ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, 0.15f, Mathf.Sin(angle) * radius));
        }
    }
}
