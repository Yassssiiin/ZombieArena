using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Runs the game's objective: survive 10 rounds, then kill the boss. Every round has more zombies, and they
// are faster and tougher. Also keeps the points, picks each zombie's type, and drops medkits.
public class WaveManager : MonoBehaviour
{
    // One kind of zombie. They all use the same model with different numbers.
    [System.Serializable]
    public class ZombieType
    {
        public string name;
        public int firstWave;          // doesn't appear before this round
        public float chance;           // 0..1
        public float health;
        public float damage;
        public float speedMultiplier;
        public float scale;
        public Color tint;
    }

    [Header("Zombie types (tried in order; the last one is the normal zombie)")]
    public ZombieType[] zombieTypes;

    [Header("Boss")]
    public GameObject bossPrefab;            // a copy of the zombie prefab with BossSlam.cs on it
    public ZombieType bossType;
    public Transform bossSpawnPoint;
    public float bossSpeed = 2.9f;
    public float timeBetweenBossHelpers = 4f; // more zombies keep coming during the boss fight
    public int maxBossHelpers = 5;

    [Header("Medkits")]
    public GameObject medkitPrefab;
    public float medkitChance = 0.2f;        // chance that a killed zombie drops one

    [Header("Spawning")]
    public GameObject zombiePrefab;
    public List<Transform> spawnPoints;      // around the edge of the arena; the warehouse door adds more
    public float timeBetweenSpawns = 1f;     // seconds between zombies inside one round
    public float timeBetweenWaves = 5f;      // breather before each round starts

    [Header("Difficulty")]
    public int startWave = 1;                // raise it in the Inspector to show a late round in a demo (11 = the boss)
    public int totalWaves = 10;
    public int zombiesInFirstWave = 4;
    public int extraZombiesPerWave = 2;      // round n has 4 + 2*(n-1) zombies: 4, 6, 8 ... 22
    public float firstWaveSpeed = 1.8f;
    public float speedIncreasePerWave = 0.15f; // round n walks at 1.8 + 0.15*(n-1) m/s
    public float healthIncreasePerWave = 0.05f; // +5% health every round

    [Header("Points")]
    public int startPoints = 500;
    public int pointsPerHit = 10;
    public int pointsPerKill = 100;

    public int CurrentWave { get; private set; }
    public int ZombiesAlive { get; private set; }
    public int Points { get; private set; }  // what the player can spend
    public int Score { get; private set; }   // everything ever earned; spending doesn't lower it
    public bool WaveInProgress { get; private set; }
    public bool BossRound { get; private set; }
    public Health Boss { get; private set; } // null until the boss appears
    public bool HasWon { get; private set; }

    // Start can be a coroutine: the whole game flow reads top to bottom, pausing with yield.
    IEnumerator Start()
    {
        Points = startPoints;

        for (int wave = startWave; wave <= totalWaves; wave++)
        {
            CurrentWave = wave;
            WaveInProgress = false;
            yield return new WaitForSeconds(timeBetweenWaves); // "ROUND n" is shown during this pause

            WaveInProgress = true;
            int zombieCount = zombiesInFirstWave + (wave - 1) * extraZombiesPerWave;
            for (int i = 0; i < zombieCount; i++)
            {
                SpawnZombie(PickType(wave));
                yield return new WaitForSeconds(timeBetweenSpawns);
            }

            yield return new WaitUntil(() => ZombiesAlive == 0); // the round ends when every zombie is dead
        }

        yield return BossFight(); // run that coroutine and wait until it is finished
        HasWon = true;            // GameUI shows the win screen
    }

    IEnumerator BossFight()
    {
        CurrentWave = totalWaves;
        BossRound = true;
        WaveInProgress = false;
        yield return new WaitForSeconds(timeBetweenWaves); // "FINAL BOSS" is shown during this pause

        WaveInProgress = true;
        Boss = Spawn(bossPrefab, bossType, bossSpawnPoint, bossSpeed, bossType.health);

        float nextHelperTime = Time.time + timeBetweenBossHelpers;
        while (!Boss.IsDead)
        {
            if (Time.time >= nextHelperTime && ZombiesAlive <= maxBossHelpers) // the boss counts as one
            {
                SpawnZombie(PickType(CurrentWave)); // runners and tanks too
                nextHelperTime = Time.time + timeBetweenBossHelpers;
            }
            yield return null; // wait one frame
        }

        // The horde falls with its boss. Then wait, so the player sees it dissolve.
        foreach (ZombieAI zombie in FindObjectsByType<ZombieAI>())
            zombie.GetComponent<Health>().TakeDamage(100000f);
        yield return new WaitForSeconds(3.5f);
    }

    // Try each special type in order; the first successful dice roll wins.
    ZombieType PickType(int wave)
    {
        foreach (ZombieType type in zombieTypes)
            if (wave >= type.firstWave && Random.value < type.chance) return type;
        return zombieTypes[zombieTypes.Length - 1]; // otherwise a normal zombie
    }

    // A zombie of this round: random place, and speed and health that grow with the round number.
    void SpawnZombie(ZombieType type)
    {
        Transform point = spawnPoints[Random.Range(0, spawnPoints.Count)];
        float speed = (firstWaveSpeed + (CurrentWave - 1) * speedIncreasePerWave) * type.speedMultiplier;
        float maxHealth = type.health * (1f + (CurrentWave - 1) * healthIncreasePerWave);
        Spawn(zombiePrefab, type, point, speed, maxHealth);
    }

    Health Spawn(GameObject prefab, ZombieType type, Transform point, float speed, float maxHealth)
    {
        GameObject zombie = Instantiate(prefab, point.position, point.rotation);
        zombie.transform.localScale = Vector3.one * type.scale;
        zombie.GetComponent<NavMeshAgent>().speed = speed;
        zombie.GetComponent<ZombieAI>().attackDamage = type.damage;
        zombie.GetComponent<ZombieEffects>().tint = type.tint;

        ZombiesAlive++;
        Health health = zombie.GetComponent<Health>();
        health.SetMaxHealth(maxHealth);
        health.onDeath.AddListener(() => OnZombieKilled(zombie.transform.position)); // count the kill when it dies
        return health;
    }

    void OnZombieKilled(Vector3 position)
    {
        ZombiesAlive--;
        AddPoints(pointsPerKill);

        if (Random.value < medkitChance)
        {
            position.y = 0.5f; // just above the floor, even if it died while climbing out
            Instantiate(medkitPrefab, position, Quaternion.identity);
        }
    }

    public void AddHitPoints() => AddPoints(pointsPerHit); // called by Gun.cs for every bullet that hits a zombie

    void AddPoints(int amount)
    {
        Points += amount;
        Score += amount;
    }

    public void Spend(int amount) => Points -= amount; // PlayerInteract.cs checks first that there are enough
}
