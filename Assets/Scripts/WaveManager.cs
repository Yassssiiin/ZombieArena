using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Runs the game's objective: survive 5 waves. Every wave has more zombies, and they walk faster.
// Also keeps the score (points per kill).
public class WaveManager : MonoBehaviour
{
    [Header("Spawning")]
    public GameObject zombiePrefab;
    public Transform[] spawnPoints;          // empty objects placed around the edge of the arena
    public float timeBetweenSpawns = 0.8f;   // seconds between zombies inside one wave
    public float timeBetweenWaves = 5f;      // breather before each wave starts

    [Header("Difficulty")]
    public int totalWaves = 5;
    public int zombiesInFirstWave = 4;
    public int extraZombiesPerWave = 3;      // wave n has 4 + 3*(n-1) zombies: 4, 7, 10, 13, 16
    public float firstWaveSpeed = 1.8f;
    public float speedIncreasePerWave = 0.4f; // wave n walks at 1.8 + 0.4*(n-1) m/s
    public int pointsPerKill = 100;

    [Header("Resupply")]
    public Gun playerGun;                    // its reserve ammo is refilled before every wave
    public int reserveAmmoPerWave = 150;     // so a player who misses a lot can't run out and get stuck

    public int CurrentWave { get; private set; }
    public int ZombiesAlive { get; private set; }
    public int Score { get; private set; }
    public bool WaveInProgress { get; private set; }
    public bool HasWon { get; private set; }

    // Start can be a coroutine: the whole game flow reads top to bottom, pausing with yield.
    IEnumerator Start()
    {
        for (int wave = 1; wave <= totalWaves; wave++)
        {
            CurrentWave = wave;
            WaveInProgress = false;
            playerGun.reserveAmmo = Mathf.Max(playerGun.reserveAmmo, reserveAmmoPerWave); // resupply (never takes ammo away)
            yield return new WaitForSeconds(timeBetweenWaves); // "WAVE n" is shown during this pause

            WaveInProgress = true;
            int zombieCount = zombiesInFirstWave + (wave - 1) * extraZombiesPerWave;
            float speed = firstWaveSpeed + (wave - 1) * speedIncreasePerWave;

            for (int i = 0; i < zombieCount; i++)
            {
                SpawnZombie(speed);
                yield return new WaitForSeconds(timeBetweenSpawns);
            }

            yield return new WaitUntil(() => ZombiesAlive == 0); // wave ends when every zombie is dead
        }

        WaveInProgress = false;
        HasWon = true; // all waves cleared: GameUI shows the win screen
    }

    void SpawnZombie(float speed)
    {
        Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
        GameObject zombie = Instantiate(zombiePrefab, point.position, point.rotation);
        zombie.GetComponent<NavMeshAgent>().speed = speed;

        ZombiesAlive++;
        zombie.GetComponent<Health>().onDeath.AddListener(OnZombieKilled); // count the kill when it dies
    }

    void OnZombieKilled()
    {
        ZombiesAlive--;
        Score += pointsPerKill;
    }
}
