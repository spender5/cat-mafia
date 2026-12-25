using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMove : MonoBehaviour
{
    public float speed = 5f;
    public float mouseSensitivity = 0.1f;
    public float gravity = -20f;
    public float jumpHeight = 1.2f;
    public Transform cam;

    CharacterController controller;
    float pitch;
    float yVelocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        if (cam == null) cam = GetComponentInChildren<Camera>().transform;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        // Look
        Vector2 look = mouse.delta.ReadValue() * mouseSensitivity;
        transform.Rotate(0, look.x, 0);
        pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
        cam.localRotation = Quaternion.Euler(pitch, 0, 0);

        // Move
        float h = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
        float v = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
        Vector3 move = Vector3.ClampMagnitude(transform.right * h + transform.forward * v, 1f);

        // Gravity and jump
        if (controller.isGrounded && yVelocity < 0) yVelocity = -2f;
        if (controller.isGrounded && kb.spaceKey.wasPressedThisFrame)
            yVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        yVelocity += gravity * Time.deltaTime;

        controller.Move((move * speed + Vector3.up * yVelocity) * Time.deltaTime);

        // Escape frees the mouse
        if (kb.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
    }
}