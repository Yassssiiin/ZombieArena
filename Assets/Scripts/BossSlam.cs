using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// The boss's special attack. Every few seconds it slams the ground and a ring of light races outwards.
// Jump over the ring, or it hurts. Below half health the boss gets angry: faster, with more slams.
// Walking and normal hits still come from ZombieAI.cs on the same object.
public class BossSlam : MonoBehaviour
{
    public float slamCooldown = 8f;
    public float slamDamage = 35f;
    public float ringSpeed = 9f;        // metres per second
    public float ringMaxRadius = 14f;
    public float jumpClearance = 0.4f;  // feet this high above the floor = the ring passes below
    public LineRenderer ring;
    public AudioClip slamSound;

    const int RingPoints = 48;

    Transform player;
    Health playerHealth;
    Health health;
    float nextSlamTime;
    bool angry;

    void Start()
    {
        player = GameObject.FindWithTag("Player").transform;
        playerHealth = player.GetComponent<Health>();
        health = GetComponent<Health>();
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
            slamCooldown *= 0.6f;
            GetComponent<NavMeshAgent>().speed *= 1.5f;
        }

        bool inRange = Vector3.Distance(transform.position, player.position) < ringMaxRadius;
        if (Time.time >= nextSlamTime && inRange)
        {
            nextSlamTime = Time.time + slamCooldown;
            StartCoroutine(Slam());
        }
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
