using UnityEngine;
using UnityEngine.AI;

// Zombie behaviour: walk to the player along the baked NavMesh, hit them when close, die when Health runs out.
[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class ZombieAI : MonoBehaviour
{
    public float attackRange = 1.6f;     // metres
    public float attackDamage = 10f;
    public float attackCooldown = 1.2f;  // seconds between hits

    NavMeshAgent agent;     // Unity's pathfinding component: finds a route around crates and walls
    Health health;
    Animator animator;      // optional: only used once a real animated model is added
    Transform player;
    Health playerHealth;
    float nextAttackTime;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        animator = GetComponentInChildren<Animator>();

        GameObject playerObject = GameObject.FindWithTag("Player");
        player = playerObject.transform;
        playerHealth = playerObject.GetComponent<Health>();

        health.onDeath.AddListener(Die); // run Die() when our Health hits zero
    }

    void Update()
    {
        if (health.IsDead) return;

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
        GetComponent<Collider>().enabled = false;    // bullets now pass through the body
        if (animator != null) animator.SetTrigger("Die");
        Destroy(gameObject, 3f);                     // remove the body after 3 seconds
    }
}
