using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// On-screen display: health, ammo, round, points, perks, boss health, FPS, red damage screen, and the win/lose screens.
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
    public TMP_Text perksText;           // names of the perks the player bought
    public GameObject bossBar;           // only visible during the boss fight
    public RectTransform bossBarFill;
    public TMP_Text centerText;          // big "ROUND 2" message between rounds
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
        bossBar.SetActive(false);
        perksText.text = "";
        playerHealth.onDamaged.AddListener(() => hitFlash = 0.5f); // lambda: a tiny unnamed function
        playerHealth.onDeath.AddListener(() => EndGame(false));
    }

    void Update()
    {
        float healthFraction = playerHealth.CurrentHealth / playerHealth.maxHealth; // 0..1

        healthText.text = Mathf.CeilToInt(playerHealth.CurrentHealth).ToString();
        healthBarFill.localScale = new Vector3(healthFraction, 1f, 1f);
        Weapon weapon = gun.Current;
        string reserve = weapon.unlimitedReserve ? "\u221E" : weapon.reserveAmmo.ToString(); // \u221E is the infinity sign
        string ammo = gun.IsReloading ? "RELOADING..." : $"{weapon.ammoInMagazine} / {reserve}";
        ammoText.text = $"<size=55%>{weapon.weaponName}</size>\n{ammo}";
        string round = waves.BossRound ? "FINAL BOSS" : $"ROUND {waves.CurrentWave}";
        waveText.text = waves.BossRound ? round : $"{round} / {waves.totalWaves}";
        scoreText.text = $"POINTS {waves.Points}";
        centerText.text = (waves.WaveInProgress || Time.timeScale == 0f) ? "" : round;

        if (waves.Boss != null)
        {
            bossBar.SetActive(!waves.Boss.IsDead);
            bossBarFill.localScale = new Vector3(waves.Boss.CurrentHealth / waves.Boss.maxHealth, 1f, 1f);
        }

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

    // Called by PerkMachine.cs. The colour is written as a rich-text tag, so each name keeps its own.
    public void ShowPerk(string perkName, Color color)
    {
        perksText.text += $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{perkName}</color>\n";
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
        endDetails.text = $"Score: {waves.Score}     Round reached: {waves.CurrentWave} / {waves.totalWaves}\n\nPress ENTER to play again";

        Time.timeScale = 0f; // freeze all movement and timers
    }
}
