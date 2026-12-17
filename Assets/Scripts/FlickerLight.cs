using UnityEngine;

// Makes a street lamp flicker like a failing bulb.
// Perlin noise gives a smooth "random" value between 0 and 1 that changes over time,
// so the brightness wobbles naturally instead of jumping around like Random.value would.
[RequireComponent(typeof(Light))]
public class FlickerLight : MonoBehaviour
{
    public float minIntensity = 5f;
    public float maxIntensity = 14f;
    public float speed = 4f;               // how fast the flicker changes
    [Range(0f, 1f)] public float blackoutChance = 0.12f; // noise below this = lamp cuts out completely

    Light lamp;
    float seed; // different starting point in the noise for each lamp, so they don't flicker in sync

    void Start()
    {
        lamp = GetComponent<Light>();
        seed = Random.Range(0f, 100f);
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(seed, Time.time * speed); // 0..1, changes smoothly

        if (noise < blackoutChance)
            lamp.intensity = 0f; // short blackout
        else
            lamp.intensity = Mathf.Lerp(minIntensity, maxIntensity, noise); // map 0..1 to min..max
    }
}
