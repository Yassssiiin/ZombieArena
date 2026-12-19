using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Lets the player buy things: look at something for sale from close by and press E.
// Also holds the links to the player's other scripts that the items for sale need.
public class PlayerInteract : MonoBehaviour
{
    public Camera playerCamera;
    public float reach = 3f;            // metres
    public TMP_Text promptText;
    public AudioSource audioSource;

    [Header("Used by the things for sale")]
    public WaveManager waves;           // keeps the points
    public Gun gun;
    public Health health;
    public PlayerController controller;
    public GameUI gameUI;

    void Update()
    {
        promptText.text = "";
        if (Time.timeScale == 0f) return; // menu or end screen

        // A short ray from the middle of the screen: is it hitting something for sale?
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!Physics.Raycast(ray, out RaycastHit hit, reach)) return;
        Buyable item = hit.collider.GetComponentInParent<Buyable>();
        if (item == null) return;

        promptText.text = item.Prompt(this);
        bool canBuy = item.CanBuy(this);
        bool affordable = waves.Points >= item.Cost;
        promptText.color = canBuy && !affordable ? new Color(1f, 0.4f, 0.35f) : Color.white; // red: too expensive

        if (Keyboard.current.eKey.wasPressedThisFrame && canBuy && affordable)
        {
            waves.Spend(item.Cost);
            audioSource.PlayOneShot(item.buySound);
            item.OnBought(this);
        }
    }
}
