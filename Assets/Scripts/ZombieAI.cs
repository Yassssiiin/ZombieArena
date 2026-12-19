using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Zombie behaviour: climb out of the ground, walk to the player along the baked NavMesh,
// hit them when close, die when Health runs out.
[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class ZombieAI : MonoBehaviour
{
    public float attackRange = 1.6f;     // metres
    public float attackDamage = 10f;
    public float attackCooldown = 1.2f;  // seconds between hits
    public bool canFlinch = true;        // the boss doesn't: bullets can't stop it

    [Header("Rising from the ground")]
    public float riseTime = 1.5f;        // seconds to climb out
    public float startDepth = 1.8f;      // how far below the floor it starts (a bit taller than the zombie)
    public ParticleSystem dirtBurst;     // dirt effect prefab played where it comes out

    NavMeshAgent agent;     // Unity's pathfinding component: finds a route around crates and walls
    Health health;
    Animator animator;      // optional: only used once a real animated model is added
    Transform player;
    Health playerHealth;
    float nextAttackTime;
    float staggerUntil;     // while Time.time is below this, the zombie is flinching and can't move
    float nextFlinchTime;   // flinch at most once per second, or a machine gun would freeze it forever
    bool rising;            // true while climbing out of the ground: no chasing or attacking yet

    // Start is a coroutine here, like WaveManager's: set up, then play the rise over several frames.
    IEnumerator Start()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        animator = GetComponentInChildren<Animator>();

        GameObject playerObject = GameObject.FindWithTag("Player");
        player = playerObject.transform;
        playerHealth = playerObject.GetComponent<Health>();

        health.onDeath.AddListener(Die); // run Die() when our Health hits zero
        health.onDamaged.AddListener(Flinch);

        // --- Rise from the ground ---
        // The NavMeshAgent starts switched off in the prefab: while on, it would snap the zombie
        // straight back onto the floor and the rise would never be seen.
        rising = true;
        Vector3 groundPosition = transform.position;
        Vector3 undergroundPosition = groundPosition + Vector3.down * startDepth * transform.localScale.y; // big zombies start deeper

        // Face the player (yaw only) so it climbs out towards them.
        Vector3 toPlayer = player.position - groundPosition;
        float yaw = Quaternion.LookRotation(new Vector3(toPlayer.x, 0f, toPlayer.z)).eulerAngles.y;

        if (dirtBurst != null)
        {
            ParticleSystem dirt = Instantiate(dirtBurst, groundPosition, Quaternion.identity);
            Destroy(dirt.gameObject, riseTime + 2f); // clean up once the last bits of dirt have landed
        }

        for (float t = 0f; t < 1f; t += Time.deltaTime / riseTime)
        {
            float eased = 1f - (1f - t) * (1f - t); // ease-out: fast at first, slows near the top
            transform.position = Vector3.Lerp(undergroundPosition, groundPosition, eased);
            // Lean forward 40 degrees while climbing, straighten up by the end.
            transform.rotation = Quaternion.Euler(40f * (1f - eased), yaw, 0f);
            yield return null; // wait one frame
        }

        transform.SetPositionAndRotation(groundPosition, Quaternion.Euler(0f, yaw, 0f));
        if (health.IsDead) yield break; // shot dead while climbing: don't start walking
        agent.enabled = true;           // on the floor now: start pathfinding
        rising = false;
    }

    // Hit reaction: play the "hurt" animation and stop walking for a moment.
    void Flinch()
    {
        if (!canFlinch || health.IsDead || Time.time < nextFlinchTime) return; // the death animation wins
        nextFlinchTime = Time.time + 1f;
        staggerUntil = Time.time + 0.35f;
        if (animator != null) animator.SetTrigger("Hit");
    }

    void Update()
    {
        if (health.IsDead || rising) return;

        if (Time.time < staggerUntil)
        {
            agent.isStopped = true; // flinching: stand still
            return;
        }

        if (playerHealth.IsDead)
        {
            agent.isStopped = true; // game over: stand still
            return;
        }

        float distance = Vector3.Distance(transform.position, player.position);

        if (distance > attackRange)
        {
            // Chase: the agent plans a path to the player and walks along it.
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
        else
        {
            // In range: stop, turn to face the player (ignoring height), and attack on a cooldown.
            agent.isStopped = true;
            Vector3 lookTarget = new Vector3(player.position.x, transform.position.y, player.position.z);
            transform.LookAt(lookTarget);

            if (Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;
                playerHealth.TakeDamage(attackDamage);
                if (animator != null) animator.SetTrigger("Attack");
            }
        }

        if (animator != null) animator.SetFloat("Speed", agent.velocity.magnitude);
    }

    void Die()
    {
        agent.enabled = false;                       // stop pathfinding
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;                       // body and head hitbox: bullets now pass through
        if (animator != null)
        {
            // One shotgun shell can hurt and kill in the same frame. A waiting "Hit" or "Attack" trigger
            // would then pull the corpse back onto its feet, so clear both and go straight to "Death".
            animator.ResetTrigger("Hit");
            animator.ResetTrigger("Attack");
            animator.CrossFadeInFixedTime("Death", 0.1f); // blend into it over 0.1 s
        }
        // ZombieEffects dissolves the body and then destroys it.
    }
}
