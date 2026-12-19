using UnityEngine;
using UnityEngine.InputSystem;

// First-person player: WASD to walk, Shift to sprint, mouse to look, Space to jump, F toggles the flashlight.
// Uses a CharacterController (collides with walls but is moved by code, not by physics forces).
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 5f;      // metres per second
    public float sprintSpeed = 7.5f;  // while holding Shift and moving forward
    [HideInInspector] public float speedMultiplier = 1f; // the Swift Feet perk sets this to 1.25
    public float jumpHeight = 1.2f;   // metres
    public float gravity = -20f;      // m/s^2, stronger than real (-9.81) so jumps feel snappy

    [Header("Mouse look")]
    public Transform cameraPivot;          // the camera, a child of the player at eye height
    public float mouseSensitivity = 0.1f;  // degrees of rotation per pixel of mouse movement

    [Header("Sprint camera effect")]
    public Camera playerCamera;
    public float normalFov = 70f;          // vertical field of view in degrees
    public float sprintFov = 80f;          // wider view = stronger feeling of speed

    [Header("Flashlight")]
    public Light flashlight;               // spot light attached to the camera

    CharacterController controller;
    float pitch;             // current up/down angle of the camera
    float verticalVelocity;  // our own gravity: CharacterController does not apply any

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked; // hide the cursor and keep it inside the window
    }

    void Update()
    {
        var keyboard = Keyboard.current;

        // Clicking in the window locks the cursor (Escape opens the pause menu, see GameMenu.cs).
        if (Mouse.current.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;

        if (Cursor.lockState == CursorLockMode.Locked) Look();
        Move(keyboard);

        if (keyboard.fKey.wasPressedThisFrame && flashlight != null)
            flashlight.enabled = !flashlight.enabled;
    }

    void Look()
    {
        // How far the mouse moved this frame, in pixels (already per-frame, so no Time.deltaTime).
        Vector2 delta = Mouse.current.delta.ReadValue() * mouseSensitivity;

        // Yaw: turn the whole body left/right around the world's up axis.
        transform.Rotate(0f, delta.x, 0f);

        // Pitch: tilt only the camera up/down, clamped so the view can't flip upside down.
        pitch = Mathf.Clamp(pitch - delta.y, -85f, 85f);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void Move(Keyboard keyboard)
    {
        // -1, 0 or +1 on each axis from the WASD keys.
        float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        float z = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);

        bool sprinting = keyboard.leftShiftKey.isPressed && z > 0f;
        float speed = (sprinting ? sprintSpeed : walkSpeed) * speedMultiplier;

        // The field of view is part of the camera's projection matrix. Lerp makes the change smooth.
        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, sprinting ? sprintFov : normalFov, 8f * Time.deltaTime);

        // Turn the input into a world direction relative to where the player is facing.
        // Normalized so walking diagonally is not faster than walking straight.
        Vector3 move = (transform.right * x + transform.forward * z).normalized * speed;

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f; // small downward push keeps the player stuck to the ground

        if (controller.isGrounded && keyboard.spaceKey.wasPressedThisFrame)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity); // physics: v = sqrt(2 * g * h)

        verticalVelocity += gravity * Time.deltaTime; // accelerate downwards every frame

        move.y = verticalVelocity;
        controller.Move(move * Time.deltaTime); // velocity * time = distance this frame
    }
}
