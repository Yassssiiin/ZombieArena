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
    public float headshotMultiplier = 2f; // a hit on a collider tagged "Head" does damage x 2
    public float range = 100f;
    public float shotsPerSecond = 8f;

    [Header("Ammo")]
    public int magazineSize = 30;
    public int reserveAmmo = 150;
    public float reloadTime = 1.5f;

    [Header("Effects")]
    public Transform gunModel;          // visible gun, child of the camera
    public Transform magazine;          // the gun's magazine part, dropped out during reload
    public ArmIK leftHandIK;            // moves the left hand onto the magazine while reloading
    public Light muzzleFlash;           // short orange flash at the barrel
    public ParticleSystem hitSparks;    // moved to each hit point and emitted (walls, crates, floor)
    public ParticleSystem bloodSpray;   // same idea, but used when we hit something with Health
    public HitFeedback hitFeedback;     // hitmarker + damage numbers on the HUD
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

    void Awake() // not Start: the start menu disables this script, and the HUD needs the ammo count already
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
            // If the thing we hit (or its parent) has Health, it's a zombie: blood and damage.
            // Otherwise it's the level: sparks. Both point away from the surface (along its normal).
            Health target = hit.collider.GetComponentInParent<Health>();
            if (target != null)
            {
                bloodSpray.transform.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal));
                bloodSpray.Emit(50);

                // Headshot: zombies have a small sphere collider on the head bone, tagged "Head",
                // so it follows the head as the walk animation moves it.
                bool headshot = hit.collider.CompareTag("Head");
                float finalDamage = headshot ? damage * headshotMultiplier : damage;

                target.TakeDamage(finalDamage);
                if (hitFeedback != null) hitFeedback.ShowHit(hit.point, finalDamage, target.IsDead, headshot);
            }
            else
            {
                hitSparks.transform.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal));
                hitSparks.Emit(12);
            }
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

    // Reload "animation" made in code instead of an animation clip. Timeline (t = 0..1):
    //   0.00-0.15  left hand moves from the handguard to the magazine
    //   0.15-0.40  hand pulls the old magazine out
    //   0.40-0.50  magazine hidden: the swap to a fresh one
    //   0.50-0.80  hand pushes the new magazine in
    //   0.80-1.00  hand goes back to the handguard
    // Meanwhile the whole gun tilts so its underside faces the camera.
    void AnimateReload()
    {
        if (!IsReloading)
        {
            gunModel.localRotation = gunRestRotation;
            reloadOffset = Vector3.zero;
            if (magazine != null)
            {
                magazine.localPosition = magazineRestPosition;
                magazine.gameObject.SetActive(true);
            }
            if (leftHandIK != null) leftHandIK.weight = 0f;
            return;
        }

        float t = (Time.time - reloadStartTime) / reloadTime; // reload progress: 0 at start, 1 when done
        float tilt = Mathf.Sin(t * Mathf.PI);                  // 0 -> 1 -> 0, smooth in and out

        // Rotate the gun on top of its rest rotation: muzzle up, turned in, and rolled onto its
        // side so the magazine faces the camera. Lift it into view too.
        gunModel.localRotation = gunRestRotation * Quaternion.Euler(-25f * tilt, -25f * tilt, -60f * tilt);
        reloadOffset = new Vector3(-0.08f, 0.12f, 0.02f) * tilt;

        if (magazine != null)
        {
            // How far the magazine is pulled out (0 = seated, 1 = fully out).
            float outAmount = 0f;
            if (t > 0.15f && t < 0.4f) outAmount = (t - 0.15f) / 0.25f;        // old magazine slides out
            else if (t >= 0.4f && t < 0.5f) outAmount = 1f;                    // at the bottom
            else if (t >= 0.5f && t < 0.8f) outAmount = 1f - (t - 0.5f) / 0.3f; // new magazine slides in
            magazine.localPosition = magazineRestPosition + Vector3.down * 0.15f * outAmount;

            // Hide it for a moment at the bottom: that is the "swap" to a fresh magazine.
            magazine.gameObject.SetActive(t < 0.4f || t > 0.5f);
        }

        if (leftHandIK != null)
        {
            // IK weight: 0 = hand on the handguard, 1 = hand on the magazine (see ArmIK.cs).
            float handWeight = 1f;
            if (t < 0.15f) handWeight = t / 0.15f;               // reaching for the magazine
            else if (t > 0.8f) handWeight = (1f - t) / 0.2f;     // going back to the handguard
            leftHandIK.weight = handWeight;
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
