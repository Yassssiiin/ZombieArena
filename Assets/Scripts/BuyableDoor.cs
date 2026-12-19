using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// The warehouse shutter: pay once and it rolls up. Zombies can't path through it while it is closed,
// because its NavMeshObstacle cuts a hole in the NavMesh. Opening it also adds spawn points inside.
public class BuyableDoor : Buyable
{
    public Transform shutter;              // the part that rolls up; its origin is at the TOP of the doorway
    public float openTime = 2f;            // seconds
    public NavMeshObstacle obstacle;
    public Transform[] spawnPointsInside;

    public bool IsOpen { get; private set; }

    public override string Prompt(PlayerInteract player) => IsOpen ? "" : $"[E]  Open the warehouse  -  {cost}";
    public override bool CanBuy(PlayerInteract player) => !IsOpen;

    public override void OnBought(PlayerInteract player)
    {
        IsOpen = true;
        player.waves.spawnPoints.AddRange(spawnPointsInside);
        StartCoroutine(Open());
    }

    IEnumerator Open()
    {
        // Squashing the height to 5% looks like rolling up, because scaling keeps the origin (the top) in place.
        for (float t = 0f; t < 1f; t += Time.deltaTime / openTime)
        {
            shutter.localScale = new Vector3(1f, Mathf.SmoothStep(1f, 0.05f, t), 1f); // slow - fast - slow
            yield return null;
        }
        obstacle.enabled = false; // the NavMesh is whole again: zombies can walk through
    }
}
