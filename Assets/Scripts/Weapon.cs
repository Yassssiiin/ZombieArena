using UnityEngine;

// The numbers and parts that make one gun different from another. One of these sits on every gun
// model under the camera. Gun.cs does the shooting and reloading.
public class Weapon : MonoBehaviour
{
    public string weaponName = "PISTOL";

    [Header("Shooting")]
    public float damage = 25f;          // per pellet
    public int pellets = 1;             // 1 = a single bullet, 8 = a shotgun shell
    public float spreadAngle = 0f;      // pellets fly up to this many degrees away from the crosshair
    public float shotsPerSecond = 5f;
    public bool automatic = false;      // true: hold the button; false: one click, one shot
    public float range = 100f;
    public float recoilKick = 0.08f;    // how far the gun jumps back per shot (metres)
    public AudioClip shotSound;

    [Header("Ammo")]
    public int magazineSize = 12;
    public int maxReserve = 60;
    public bool unlimitedReserve = false; // the pistol: the player can never be stuck without ammo
    public float reloadTime = 1.5f;
    [HideInInspector] public int ammoInMagazine;
    [HideInInspector] public int reserveAmmo;

    [Header("Model parts")]
    public Vector3 viewOffset;          // moves gun and hands on the screen (a pistol is held further forward)
    public float reloadTilt = 1f;       // how much the gun turns during the reload (1 = the full rifle movement)
    public Transform magazine;          // dropped out during the reload (empty for the shotgun)
    public Transform leftHandRest;      // where the left hand holds this gun
    public Transform leftHandReload;    // where the left hand goes during the reload
    public Transform muzzle;            // the end of the barrel, for the muzzle flash

    public Transform[] pumpParts;       // the shotgun's sliding handle (empty for the other guns)

    [HideInInspector] public Vector3 magazineRestPosition;
    Vector3[] pumpRestPositions;

    void Awake()
    {
        pumpRestPositions = new Vector3[pumpParts.Length];
        for (int i = 0; i < pumpParts.Length; i++) pumpRestPositions[i] = pumpParts[i].localPosition;
    }

    // Slide the pump handle away from its rest position (offset in world space).
    public void MovePump(Vector3 offset)
    {
        for (int i = 0; i < pumpParts.Length; i++)
            pumpParts[i].localPosition = pumpRestPositions[i] + pumpParts[i].parent.InverseTransformVector(offset);
    }

    public void FillAmmo()
    {
        ammoInMagazine = magazineSize;
        reserveAmmo = maxReserve;
    }
}
