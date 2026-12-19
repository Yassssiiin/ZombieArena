using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// On-screen display: health, ammo, wave, score, FPS, red damage screen, and the win/lose screens.
// It only reads values from the other scripts; it never changes the gameplay itself
// (except freezing the game and disabling the player when the game ends).
public class GameUI : MonoBehaviour
{
    [Header("Game scripts to read from")]
    public Health playerHealth;
    public Gun gun;
    public WaveManager waves;
    public PlayerController playerController;

    [Header("HUD")]
    public TMP_Text healthText;
    public RectTransform healthBarFill;  // scaled horizontally from 0 to 1 with health
    public TMP_Text ammoText;
    public TMP_Text waveText;
    public TMP_Text scoreText;
    public TMP_Text centerText;          // big "WAVE 2" message between waves
    public TMP_Text fpsText;
    public Image damageOverlay;          // full-screen red image; its alpha is changed every frame

    [Header("End screen")]
    public GameObject endScreen;
    public TMP_Text endTitle;
    public TMP_Text endDetails;

    float hitFlash;      // jumps up when the player is hit, then fades back to 0
    float smoothedFps;
    bool gameOver;
    public bool IsGameOver => gameOver; // read by GameMenu

    void Start()
    {
        endScreen.SetActive(false);
        playerHealth.onDamaged.AddListener(() => hitFlash = 0.5f); // lambda: a tiny unnamed function
        playerHealth.onDeath.AddListener(() => EndGame(false));
    }

    void Update()
    {
        float healthFraction = playerHealth.CurrentHealth / playerHealth.maxHealth; // 0..1

        healthText.text = Mathf.CeilToInt(playerHealth.CurrentHealth).ToString();
        healthBarFill.localScale = new Vector3(healthFraction, 1f, 1f);
        ammoText.text = gun.IsReloading ? "RELOADING..." : $"{gun.AmmoInMagazine} / {gun.reserveAmmo}";
        waveText.text = $"WAVE {waves.CurrentWave} / {waves.totalWaves}";
        scoreText.text = $"SCORE {waves.Score}";
        centerText.text = (waves.WaveInProgress || Time.timeScale == 0f) ? "" : $"WAVE {waves.CurrentWave}";

        // Red screen: a short flash on every hit, plus a steady red tint below 30% health.
        hitFlash = Mathf.Max(hitFlash - Time.deltaTime, 0f);
        float lowHealthTint = Mathf.Clamp01(1f - healthFraction / 0.3f) * 0.45f;
        damageOverlay.color = new Color(0.6f, 0f, 0f, Mathf.Max(hitFlash, lowHealthTint));

        // Frames per second = 1 / time the last frame took. Smoothed so the number is readable.
        smoothedFps = Mathf.Lerp(smoothedFps, 1f / Time.unscaledDeltaTime, 0.05f);
        fpsText.text = $"{smoothedFps:F0} FPS";

        if (!gameOver && waves.HasWon) EndGame(true);

        // After the game ends, Enter reloads the scene to play again.
        if (gameOver && Keyboard.current.enterKey.wasPressedThisFrame)
        {
            GameMenu.skipMenu = true; // straight into a new game, not back to the start menu
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    void EndGame(bool won)
    {
        gameOver = true;
        playerController.enabled = false; // stop movement and shooting
        gun.enabled = false;
        Cursor.lockState = CursorLockMode.None;

        endScreen.SetActive(true);
        endTitle.text = won ? "YOU SURVIVED" : "YOU DIED";
        endTitle.color = won ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.25f, 0.2f);
        endDetails.text = $"Score: {waves.Score}     Wave reached: {waves.CurrentWave} / {waves.totalWaves}\n\nPress ENTER to play again";

        Time.timeScale = 0f; // freeze all movement and timers
    }
}
