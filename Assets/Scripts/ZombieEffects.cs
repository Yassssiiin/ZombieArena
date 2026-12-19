using System.Collections;
using UnityEngine;

// Everything about a zombie that is only for show: its voice, its skin tint, and dissolving after death.
// The look is drawn by our own shader, Assets/Shaders/Zombie.shader.
public class ZombieEffects : MonoBehaviour
{
    [Header("Sounds (3D: louder when closer)")]
    public AudioSource audioSource;
    public AudioClip[] groans;
    public AudioClip riseSound;
    public AudioClip painSound;

    [Header("Dissolve")]
    public float dissolveDelay = 1.5f;  // let the death animation finish first
    public float dissolveTime = 1.4f;

    [HideInInspector] public Color tint = Color.white; // set by WaveManager for each zombie type

    Renderer[] renderers;
    MaterialPropertyBlock properties;   // per-zombie shader values, without copying the material
    Health health;
    float nextGroanTime;

    void Start()
    {
        renderers = GetComponentsInChildren<Renderer>();
        properties = new MaterialPropertyBlock();
        SetShaderValues(0f);

        health = GetComponent<Health>();
        health.onDamaged.AddListener(PainSound);
        health.onDeath.AddListener(() => StartCoroutine(Dissolve()));

        audioSource.pitch = Random.Range(0.9f, 1.1f) / transform.localScale.y; // big zombies sound deeper
        audioSource.PlayOneShot(riseSound);
        nextGroanTime = Time.time + Random.Range(1.5f, 4f);
    }

    void Update()
    {
        if (health.IsDead || Time.time < nextGroanTime) return;
        nextGroanTime = Time.time + Random.Range(4f, 9f);
        audioSource.PlayOneShot(groans[Random.Range(0, groans.Length)]);
    }

    void PainSound()
    {
        if (!audioSource.isPlaying) audioSource.PlayOneShot(painSound); // don't stack it on every bullet
    }

    // Raise the shader's _Dissolve value from 0 (solid) to 1 (gone), then delete the zombie.
    IEnumerator Dissolve()
    {
        yield return new WaitForSeconds(dissolveDelay);
        for (float t = 0f; t < 1f; t += Time.deltaTime / dissolveTime)
        {
            SetShaderValues(t);
            yield return null;
        }
        Destroy(gameObject);
    }

    void SetShaderValues(float dissolve)
    {
        properties.SetFloat("_Dissolve", dissolve);
        properties.SetColor("_Tint", tint);
        foreach (Renderer r in renderers) r.SetPropertyBlock(properties);
    }
}
