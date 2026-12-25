using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 8f;
    public float runSpeed = 12f;
    public float rotationSpeed = 12f;
    public float gravity = -20f;
    public float jumpHeight = 1.2f;

    [Header("References")]
    public Transform cameraTransform;
    public Animator animator;

    [HideInInspector] public bool aimMode = false;

    private CharacterController controller;
    private CameraFollow aimCam;
    private Vector3 velocity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (cameraTransform != null)
            aimCam = cameraTransform.GetComponent<CameraFollow>();
    }

    void Update()
    {
        bool isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0)
            velocity.y = -2f;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        bool running = Input.GetKey(KeyCode.LeftShift);
        float speed = running ? runSpeed : walkSpeed;

        Vector3 moveDir;
        bool walkingBackward = false;

        if (aimMode && aimCam != null)
        {
            // Fight: the camera owns the facing, and the cat copies it this frame
            transform.rotation = Quaternion.Euler(0f, aimCam.AimYaw, 0f);

            // W moves forward, S moves backward, and the cat keeps facing forward.
            // A and D are used by the camera to turn, not to move.
            moveDir = transform.forward * v;
            controller.Move(moveDir * speed * Time.deltaTime);

            walkingBackward = v < 0f;
        }
        else
        {
            // Free: move relative to the camera and turn toward the movement
            Vector3 camForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            Vector3 camRight = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            moveDir = camForward * v + camRight * h;

            if (moveDir.sqrMagnitude > 1f)
                moveDir.Normalize();

            controller.Move(moveDir * speed * Time.deltaTime);

            if (moveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }
        }

        if (Input.GetButtonDown("Jump") && isGrounded)
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        if (animator != null)
        {
            float animSpeed = moveDir.magnitude * (running ? 1f : 0.5f);
            animator.SetFloat("Speed", animSpeed, 0.1f, Time.deltaTime);
            animator.SetBool("Grounded", isGrounded);
            animator.SetBool("Backward", walkingBackward);
        }
    }
}