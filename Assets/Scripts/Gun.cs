using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Shoots, reloads and switches the player's weapons. Left click fires, R reloads, 1 / 2 or the mouse
// wheel switches. The differences between the guns are numbers stored in Weapon.cs.
// "Hitscan" means there is no bullet object: a ray is cast from the screen centre and
// whatever it hits first is damaged instantly.
public class Gun : MonoBehaviour
{
    [Header("Weapons")]
    public Weapon startWeapon;          // the pistol
    public int maxWeapons = 2;          // buying a third one replaces the one in your hands

    [Header("Shooting")]
    public Camera playerCamera;
    public float headshotMultiplier = 2f; // a hit on a collider tagged "Head" does damage x 2
    public WaveManager waves;           // gets told about hits, which earn points

    public float clickMemory = 0.4f;    // seconds an early click is remembered until the gun is ready

    [Header("Effects")]
    public Transform gunModel;          // parent of all gun models and the arms, child of the camera
    public ArmIK leftHandIK;            // keeps the left hand on the gun, or on the magazine while reloading
    public Transform leftHandGoal;      // the point the left hand follows; moved by this script
    public Light muzzleFlash;           // short orange flash at the barrel
    public ParticleSystem hitSparks;    // moved to each hit point and emitted (walls, crates, floor)
    public ParticleSystem bloodSpray;   // same idea, but used when we hit something with Health
    public HitFeedback hitFeedback;     // hitmarker + damage numbers on the HUD
    public AudioSource audioSource;
    public AudioClip reloadSound;

    [HideInInspector] public float reloadTimeMultiplier = 1f; // the Quick Hands perk sets this to 0.5

    public Weapon Current { get; private set; }  // the weapon in the player's hands
    public bool IsReloading { get; private set; }

    readonly List<Weapon> owned = new List<Weapon>();
    float lastShotTime = -10f;
    float lastClickTime = -10f;
    float nextShotTime;        // earliest time the next shot is allowed (controls fire rate)
    Vector3 gunRestPosition;   // where the gun returns to after recoil
    Quaternion gunRestRotation;
    float reloadStartTime;
    float reloadDuration;
    Vector3 reloadOffset;      // extra position offset while reloading (zero otherwise)

    void Awake() // not Start: the start menu disables this script, and the HUD needs the ammo count already
    {
        gunRestPosition = gunModel.localPosition;
        gunRestRotation = gunModel.localRotation;
        muzzleFlash.enabled = false;
        GiveWeapon(startWeapon);
    }

    void Update()
    {
        AnimateReload();

        // Smoothly move the gun back to rest (plus any reload offset) after a recoil kick.
        gunModel.localPosition = Vector3.Lerp(gunModel.localPosition, gunRestPosition + Current.viewOffset + reloadOffset, 10f * Time.deltaTime);

        if (IsReloading || Time.timeScale == 0f) return; // no shooting or switching while reloading or paused

        var keyboard = Keyboard.current;
        var mouse = Mouse.current;

        if (keyboard.digit1Key.wasPressedThisFrame) Equip(owned[0]);
        else if (keyboard.digit2Key.wasPressedThisFrame && owned.Count > 1) Equip(owned[1]);
        else if (mouse.scroll.ReadValue().y != 0f) Equip(owned[(owned.IndexOf(Current) + 1) % owned.Count]); // next, wrapping around

        // Automatic guns fire while the button is held, the others once per click. A click that comes
        // a little too early is remembered, so fast clicking never loses a shot.
        if (mouse.leftButton.wasPressedThisFrame) lastClickTime = Time.time;
        bool trigger = Current.automatic ? mouse.leftButton.isPressed : Time.time - lastClickTime < clickMemory;

        if (keyboard.rKey.wasPressedThisFrame)
        {
            StartCoroutine(Reload());
        }
        else if (trigger && Time.time >= nextShotTime)
        {
            if (Current.ammoInMagazine > 0) Shoot();
            else StartCoroutine(Reload()); // empty magazine: reload automatically
        }
    }

    public bool Owns(Weapon weapon) => owned.Contains(weapon);

    // Called at the start and by WallBuy.cs. With full hands, the new gun replaces the current one.
    public void GiveWeapon(Weapon weapon)
    {
        if (owned.Count < maxWeapons) owned.Add(weapon);
        else owned[owned.IndexOf(Current)] = weapon;

        if (weapon.magazine != null) weapon.magazineRestPosition = weapon.magazine.localPosition;
        weapon.FillAmmo();
        Equip(weapon);
    }

    // Show the chosen gun model and hide the old one.
    void Equip(Weapon weapon)
    {
        if (weapon == Current) return;
        if (Current != null) Current.gameObject.SetActive(false);
        Current = weapon;
        Current.gameObject.SetActive(true);
        muzzleFlash.transform.position = Current.muzzle.position;
        gunModel.localPosition = gunRestPosition + Current.viewOffset + Vector3.down * 0.25f; // comes up from below: a quick "draw"
    }

    void Shoot()
    {
        lastShotTime = Time.time;
        lastClickTime = -10f; // this click is used up
        nextShotTime = Time.time + 1f / Current.shotsPerSecond;
        Current.ammoInMagazine--;

        for (int i = 0; i < Current.pellets; i++) FireRay();

        gunModel.localPosition -= Vector3.forward * Current.recoilKick; // recoil: push the gun backwards
        StartCoroutine(FlashMuzzle());
        audioSource.PlayOneShot(Current.shotSound);
    }

    // One bullet or one shotgun pellet.
    void FireRay()
    {
        // Ray through the middle of the screen (viewport 0.5, 0.5), where the crosshair is.
        // The player is on the "Ignore Raycast" layer, so aiming at your feet can't hit your own collider.
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        // Spread: tilt the ray by a random angle (a random point inside a circle, in degrees).
        Vector2 spread = Random.insideUnitCircle * Current.spreadAngle;
        ray.direction = playerCamera.transform.rotation * Quaternion.Euler(spread.y, spread.x, 0f) * Vector3.forward;

        if (!Physics.Raycast(ray, out RaycastHit hit, Current.range)) return;

        // If the thing we hit (or its parent) has Health, it's a zombie: blood and damage.
        // Otherwise it's the level: sparks. Both point away from the surface (along its normal).
        Health target = hit.collider.GetComponentInParent<Health>();
        if (target != null)
        {
            bloodSpray.transform.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal));
            bloodSpray.Emit(50 / Current.pellets);

            // Headshot: zombies have a small sphere collider on the head bone, tagged "Head",
            // so it follows the head as the walk animation moves it.
            bool headshot = hit.collider.CompareTag("Head");
            float finalDamage = headshot ? Current.damage * headshotMultiplier : Current.damage;

            target.TakeDamage(finalDamage);
            waves.AddHitPoints();
            hitFeedback.ShowHit(hit.point, finalDamage, target.IsDead, headshot);
        }
        else
        {
            hitSparks.transform.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal));
            hitSparks.Emit(12 / Current.pellets + 1);
        }
    }

    // Coroutine: turns the flash on, waits 0.05 s without freezing the game, turns it off.
    IEnumerator FlashMuzzle()
    {
        muzzleFlash.enabled = true;
        yield return new WaitForSeconds(0.05f);
        muzzleFlash.enabled = false;
    }

    // Reload "animation" made in code instead of an animation clip. Timeline (t = 0..1):
    //   0.00-0.15  left hand moves from the gun to the magazine
    //   0.15-0.40  hand pulls the old magazine out
    //   0.40-0.50  magazine hidden: the swap to a fresh one
    //   0.50-0.80  hand pushes the new magazine in
    //   0.80-1.00  hand goes back to holding the gun
    // Meanwhile the whole gun tilts so its underside faces the camera.
    void AnimateReload()
    {
        float t = IsReloading ? (Time.time - reloadStartTime) / reloadDuration : 0f; // 0 at start, 1 when done
        float tilt = Mathf.Sin(t * Mathf.PI) * Current.reloadTilt;                   // 0 -> 1 -> 0, smooth in and out

        // Rotate the gun on top of its rest rotation: muzzle up, turned in, and rolled onto its
        // side so the magazine faces the camera. Lift it into view too.
        gunModel.localRotation = gunRestRotation * Quaternion.Euler(-25f * tilt, -25f * tilt, -60f * tilt);
        reloadOffset = new Vector3(-0.08f, 0.12f, 0.02f) * tilt;

        if (Current.magazine != null)
        {
            // How far the magazine is pulled out (0 = seated, 1 = fully out).
            float outAmount = 0f;
            if (t > 0.15f && t < 0.4f) outAmount = (t - 0.15f) / 0.25f;        // old magazine slides out
            else if (t >= 0.4f && t < 0.5f) outAmount = 1f;                    // at the bottom
            else if (t >= 0.5f && t < 0.8f) outAmount = 1f - (t - 0.5f) / 0.3f; // new magazine slides in
            Vector3 down = Current.magazine.parent.InverseTransformVector(-gunModel.up * 0.15f); // 15 cm, in the parent's units
            Current.magazine.localPosition = Current.magazineRestPosition + down * outAmount;

            // Hide it for a moment at the bottom: that is the "swap" to a fresh magazine.
            Current.magazine.gameObject.SetActive(t < 0.4f || t > 0.5f);
        }

        // Pump: between two shots the handle slides 9 cm back and forward again, and the left hand follows it.
        float pumpTime = Mathf.Clamp01((Time.time - lastShotTime) * Current.shotsPerSecond); // 0 = just fired, 1 = ready
        float pumpBack = Mathf.Sin(Mathf.InverseLerp(0.2f, 0.9f, pumpTime) * Mathf.PI);     // 0 -> 1 -> 0
        Vector3 pumpOffset = Current.pumpParts.Length > 0 ? -gunModel.forward * 0.09f * pumpBack : Vector3.zero;
        Current.MovePump(pumpOffset);

        // Left hand: 0 = holding the gun, 1 = on the magazine. ArmIK bends the arm to reach the goal.
        float toMagazine = 0f;
        if (IsReloading)
        {
            toMagazine = 1f;
            if (t < 0.15f) toMagazine = t / 0.15f;             // reaching for the magazine
            else if (t > 0.8f) toMagazine = (1f - t) / 0.2f;   // going back
        }
        Transform rest = Current.leftHandRest, reload = Current.leftHandReload;
        leftHandGoal.SetPositionAndRotation(
            Vector3.Lerp(rest.position, reload.position, toMagazine) + pumpOffset,
            Quaternion.Slerp(rest.rotation, reload.rotation, toMagazine));
    }

    IEnumerator Reload()
    {
        Weapon w = Current;
        if (w.ammoInMagazine == w.magazineSize || w.reserveAmmo == 0) yield break; // nothing to do

        IsReloading = true;
        reloadStartTime = Time.time;
        reloadDuration = w.reloadTime * reloadTimeMultiplier;
        audioSource.PlayOneShot(reloadSound);
        yield return new WaitForSeconds(reloadDuration);

        // Move bullets from the reserve into the magazine, but only as many as we have.
        int bulletsTaken = Mathf.Min(w.magazineSize - w.ammoInMagazine, w.reserveAmmo);
        w.ammoInMagazine += bulletsTaken;
        if (!w.unlimitedReserve) w.reserveAmmo -= bulletsTaken;
        IsReloading = false;
    }
}
