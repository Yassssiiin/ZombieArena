using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Hitscan rifle: hold left click to fire, R to reload.
// A "hitscan" gun has no bullet object: a ray is cast from the screen centre and
// whatever it hits first is damaged instantly.
public class Gun : MonoBehaviour
{
    [Header("Shooting")]
    public Camera playerCamera;
    public float damage = 25f;
    public float range = 100f;
    public float shotsPerSecond = 8f;

    [Header("Ammo")]
    public int magazineSize = 30;
    public int reserveAmmo = 150;
    public float reloadTime = 1.5f;

    [Header("Effects")]
    public Transform gunModel;          // visible gun, child of the camera
    public Light muzzleFlash;           // short orange flash at the barrel
    public ParticleSystem hitSparks;    // moved to each hit point and emitted
    public float recoilKick = 0.08f;    // how far the gun jumps back per shot (metres)
    public AudioSource audioSource;
    public AudioClip shotSound;
    public AudioClip reloadSound;

    public int AmmoInMagazine { get; private set; }
    public bool IsReloading { get; private set; }

    float nextShotTime;        // earliest time the next shot is allowed (controls fire rate)
    Vector3 gunRestPosition;   // where the gun returns to after recoil

    void Start()
    {
        AmmoInMagazine = magazineSize;
        gunRestPosition = gunModel.localPosition;
        muzzleFlash.enabled = false;
    }

    void Update()
    {
        // Smoothly move the gun back to rest after a recoil kick.
        gunModel.localPosition = Vector3.Lerp(gunModel.localPosition, gunRestPosition, 10f * Time.deltaTime);

        if (IsReloading || Time.timeScale == 0f) return; // no shooting while reloading or paused

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            StartCoroutine(Reload());
        }
        else if (Mouse.current.leftButton.isPressed && Time.time >= nextShotTime)
        {
            if (AmmoInMagazine > 0) Shoot();
            else StartCoroutine(Reload()); // empty magazine: reload automatically
        }
    }

    void Shoot()
    {
        nextShotTime = Time.time + 1f / shotsPerSecond;
        AmmoInMagazine--;

        // Ray through the middle of the screen (viewport 0.5, 0.5), where the crosshair is.
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, range))
        {
            // Sparks at the impact point, pointing away from the surface (along its normal).
            hitSparks.transform.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal));
            hitSparks.Emit(12);

            // If the thing we hit (or its parent) has Health, damage it.
            Health target = hit.collider.GetComponentInParent<Health>();
            if (target != null) target.TakeDamage(damage);
        }

        gunModel.localPosition -= Vector3.forward * recoilKick; // recoil: push the gun backwards
        StartCoroutine(FlashMuzzle());
        if (shotSound != null) audioSource.PlayOneShot(shotSound);
    }

    // Coroutine: turns the flash on, waits 0.05 s without freezing the game, turns it off.
    IEnumerator FlashMuzzle()
    {
        muzzleFlash.enabled = true;
        yield return new WaitForSeconds(0.05f);
        muzzleFlash.enabled = false;
    }

    IEnumerator Reload()
    {
        if (AmmoInMagazine == magazineSize || reserveAmmo == 0) yield break; // nothing to do

        IsReloading = true;
        if (reloadSound != null) audioSource.PlayOneShot(reloadSound);
        yield return new WaitForSeconds(reloadTime);

        // Move bullets from the reserve into the magazine, but only as many as we have.
        int bulletsTaken = Mathf.Min(magazineSize - AmmoInMagazine, reserveAmmo);
        AmmoInMagazine += bulletsTaken;
        reserveAmmo -= bulletsTaken;
        IsReloading = false;
    }
}
