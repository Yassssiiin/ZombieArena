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
    public Transform magazine;          // the gun's magazine part, dropped out during reload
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
    Quaternion gunRestRotation;
    Vector3 magazineRestPosition;
    float reloadStartTime;
    Vector3 reloadOffset;      // extra position offset while reloading (zero otherwise)

    void Start()
    {
        AmmoInMagazine = magazineSize;
        gunRestPosition = gunModel.localPosition;
        gunRestRotation = gunModel.localRotation;
        if (magazine != null) magazineRestPosition = magazine.localPosition;
        muzzleFlash.enabled = false;
    }

    void Update()
    {
        AnimateReload();

        // Smoothly move the gun back to rest (plus any reload offset) after a recoil kick.
        gunModel.localPosition = Vector3.Lerp(gunModel.localPosition, gunRestPosition + reloadOffset, 10f * Time.deltaTime);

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

    // Reload "animation" made in code instead of an animation clip:
    // the gun tilts sideways and the magazine drops out, then both come back.
    void AnimateReload()
    {
        if (!IsReloading)
        {
            gunModel.localRotation = gunRestRotation;
            reloadOffset = Vector3.zero;
            if (magazine != null) magazine.localPosition = magazineRestPosition;
            return;
        }

        float t = (Time.time - reloadStartTime) / reloadTime; // reload progress: 0 at start, 1 when done
        float tilt = Mathf.Sin(t * Mathf.PI);                  // 0 -> 1 -> 0, smooth in and out

        // Rotate the gun on top of its rest rotation (muzzle up, turned in, rolled so the
        // magazine faces the camera) and pull it towards the centre of the screen.
        gunModel.localRotation = gunRestRotation * Quaternion.Euler(-20f * tilt, -20f * tilt, -45f * tilt);
        reloadOffset = new Vector3(-0.06f, -0.03f, 0.02f) * tilt;

        if (magazine != null)
        {
            // Out during the first half, back in during the second (a "V" shape from 0 to 1 to 0).
            float drop = t < 0.5f ? t * 2f : (1f - t) * 2f;
            magazine.localPosition = magazineRestPosition + Vector3.down * 0.25f * drop;
        }
    }

    IEnumerator Reload()
    {
        if (AmmoInMagazine == magazineSize || reserveAmmo == 0) yield break; // nothing to do

        IsReloading = true;
        reloadStartTime = Time.time;
        if (reloadSound != null) audioSource.PlayOneShot(reloadSound);
        yield return new WaitForSeconds(reloadTime);

        // Move bullets from the reserve into the magazine, but only as many as we have.
        int bulletsTaken = Mathf.Min(magazineSize - AmmoInMagazine, reserveAmmo);
        AmmoInMagazine += bulletsTaken;
        reserveAmmo -= bulletsTaken;
        IsReloading = false;
    }
}
