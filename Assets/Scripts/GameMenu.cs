using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Unity.Scripting.LifecycleManagement;

// Start menu and pause menu. Both are the same dark panel with different text.
// While it is open, time is frozen (timeScale 0) and the player can't move or shoot.
[NoAutoStaticsCleanup] // tells Unity we keep the static skipMenu value on purpose
public class GameMenu : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text title;
    public TMP_Text details;
    public GameUI gameUI;
    public PlayerController playerController;
    public Gun gun;
    public AudioSource ambience;     // night crickets: keep playing while the menu is open

    public static bool skipMenu;     // static = survives a scene reload, so "restart" goes straight into the game

    const string Controls = "WASD  move      SHIFT  sprint      SPACE  jump\nMOUSE  look and shoot      R  reload      F  flashlight\n1 / 2 or WHEEL  switch weapon      E  buy\n\n";

    bool started; // false on the start menu, true once the game has begun

    void Start()
    {
        ambience.ignoreListenerPause = true;
        if (skipMenu) Resume();
        else Open("ZOMBIE ARENA", "Survive 10 rounds, then kill the boss. Earn points, buy guns and perks.\n\n" + Controls + "ENTER  start      Q  quit");
        skipMenu = false;
    }

    void Update()
    {
        if (gameUI.IsGameOver) return; // the win/lose screen is in charge now
        var keyboard = Keyboard.current;

        if (!panel.activeSelf)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
                Open("PAUSED", Controls + "ENTER  resume      R  restart      Q  quit");
            return;
        }

        if (keyboard.enterKey.wasPressedThisFrame) Resume();
        else if (keyboard.qKey.wasPressedThisFrame) Application.Quit(); // only works in the built game
        else if (started && keyboard.rKey.wasPressedThisFrame)
        {
            skipMenu = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    void Open(string titleText, string detailsText)
    {
        title.text = titleText;
        details.text = detailsText;
        SetRunning(false);
    }

    void Resume()
    {
        started = true;
        SetRunning(true);
    }

    void SetRunning(bool running)
    {
        panel.SetActive(!running);
        playerController.enabled = running;
        gun.enabled = running;
        Time.timeScale = running ? 1f : 0f;
        AudioListener.pause = !running;
        Cursor.lockState = running ? CursorLockMode.Locked : CursorLockMode.None;
    }
}
