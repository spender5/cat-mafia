using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Third-person bartender controller for the black mafia cat: WASD / arrows to move relative to
/// the camera, Shift to sprint, Space to jump. Uses the new Input System and a CharacterController.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class CatMafiaPlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float walkSpeed = 3.6f;
    [SerializeField] float sprintSpeed = 5.6f;
    [SerializeField] float acceleration = 24f;
    [SerializeField] float rotationSharpness = 13f;
    [SerializeField] float gravity = 24f;
    [SerializeField] float jumpHeight = 1.05f;
    [SerializeField] float coyoteTime = .1f;

    [Header("Camera")]
    [Tooltip("Optional; defaults to Camera.main.")]
    [SerializeField] Transform cameraTransform;

    CharacterController controller;
    Vector3 planarVelocity;
    float verticalVelocity;
    float lastGroundedTime = -10f;
    Vector2 moveInput;
    bool sprintHeld;
    bool jumpQueued;

    public float PlanarSpeed => controller ? new Vector2(controller.velocity.x, controller.velocity.z).magnitude : 0f;
    public bool IsGrounded => controller && controller.isGrounded;
    public bool IsSprinting { get; private set; }
    public Vector3 Velocity => controller ? controller.velocity : Vector3.zero;
    public Vector2 MoveInput => moveInput;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        moveInput = Vector2.zero;
        sprintHeld = false;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) moveInput.y += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) moveInput.y -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) moveInput.x += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) moveInput.x -= 1f;
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();
            sprintHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            if (keyboard.spaceKey.wasPressedThisFrame) jumpQueued = true;
        }
    }

    void FixedUpdate()
    {
        Move(Time.fixedDeltaTime);
    }

    void Move(float dt)
    {
        if (!controller) return;
        if (dt <= 0f) return;

        Transform cam = cameraTransform ? cameraTransform : (Camera.main ? Camera.main.transform : null);
        Vector3 forward = cam ? cam.forward : Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < .001f) forward = Vector3.forward;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        Vector3 wish = forward * moveInput.y + right * moveInput.x;
        IsSprinting = sprintHeld && wish.sqrMagnitude > 0.01f;
        float targetSpeed = IsSprinting ? sprintSpeed : walkSpeed;
        Vector3 targetVelocity = wish * targetSpeed;
        planarVelocity = Vector3.MoveTowards(planarVelocity, targetVelocity, acceleration * dt);

        if (controller.isGrounded)
        {
            lastGroundedTime = Time.time;
            if (verticalVelocity < 0f) verticalVelocity = -2.5f;
        }
        if (jumpQueued)
        {
            jumpQueued = false;
            if (controller.isGrounded || Time.time - lastGroundedTime <= coyoteTime)
            {
                verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
                lastGroundedTime = -10f;
            }
        }
        verticalVelocity -= gravity * dt;

        Vector3 motion = planarVelocity + Vector3.up * verticalVelocity;
        controller.Move(motion * dt);

        Vector3 facing = new Vector3(planarVelocity.x, 0f, planarVelocity.z);
        if (facing.sqrMagnitude > 0.06f)
        {
            Quaternion target = Quaternion.LookRotation(facing);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-rotationSharpness * dt));
        }
    }
}
