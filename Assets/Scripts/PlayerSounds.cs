using UnityEngine;

// Footsteps and the "ouch" sound. The gun plays its own sounds (see Gun.cs).
public class PlayerSounds : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip[] footsteps;       // one is picked at random so steps don't sound like a machine
    public AudioClip hurtSound;
    public float stepLength = 2.2f;     // metres walked between two footsteps

    CharacterController controller;
    float distanceWalked;               // since the last footstep

    void Start()
    {
        controller = GetComponent<CharacterController>();
        GetComponent<Health>().onDamaged.AddListener(() => audioSource.PlayOneShot(hurtSound));
    }

    void Update()
    {
        if (!controller.isGrounded) return; // no footsteps in the air

        // Counting distance instead of time makes the steps speed up by themselves when sprinting.
        Vector3 velocity = controller.velocity;
        velocity.y = 0f;
        distanceWalked += velocity.magnitude * Time.deltaTime;

        if (distanceWalked >= stepLength)
        {
            distanceWalked = 0f;
            audioSource.PlayOneShot(footsteps[Random.Range(0, footsteps.Length)], 0.35f); // 0.35 = volume
        }
    }
}
