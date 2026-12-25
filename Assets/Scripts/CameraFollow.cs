using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;

    [Header("Free camera")]
    public float distance = 6f;
    public float minDistance = 2f;
    public float maxDistance = 12f;
    public float zoomSpeed = 3f;
    public float keyZoomSpeed = 6f;
    public float orbitSensitivity = 5f;
    public float heightOffset = 1.5f;
    public float minPitch = -20f;
    public float maxPitch = 60f;

    [Header("Aim mode (over the shoulder)")]
    public bool aimMode = false;
    public float aimSensitivity = 20f;
    public float aimKeyTurnSpeed = 60f;
    public float aimDistance = 5f;
    public float aimPivotHeight = 1.5f;
    public float shoulderOffset = 0.8f;
    public float aimMinPitch = -30f;
    public float aimMaxPitch = 50f;

    private float yaw;
    private float pitch = 15f;
    private PlayerController playerCtrl;
    private Texture2D whiteTex;
    private bool lastAimMode = false;

    // The cat reads this to face the same way as the camera
    public float AimYaw => yaw;

    void Start()
    {
        yaw = transform.eulerAngles.y;
        SetCursorForAim(false);
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (playerCtrl == null)
            playerCtrl = target.GetComponent<PlayerController>();

        if (playerCtrl != null)
            playerCtrl.aimMode = aimMode;

        // Only change the cursor when the mode actually switches
        if (aimMode != lastAimMode)
        {
            SetCursorForAim(aimMode);
            lastAimMode = aimMode;
        }

        if (aimMode)
        {
            // Mouse turns and tilts the view. A and D turn it slowly.
            yaw += Input.GetAxisRaw("Mouse X") * aimSensitivity * Time.deltaTime * 60f;
            if (Input.GetKey(KeyCode.A)) yaw -= aimKeyTurnSpeed * Time.deltaTime;
            if (Input.GetKey(KeyCode.D)) yaw += aimKeyTurnSpeed * Time.deltaTime;

            pitch -= Input.GetAxisRaw("Mouse Y") * aimSensitivity * Time.deltaTime * 60f;
            pitch = Mathf.Clamp(pitch, aimMinPitch, aimMaxPitch);

            // Over the shoulder: behind the cat, slightly right, above the shoulder
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + Vector3.up * aimPivotHeight;
            transform.position = pivot + rot * Vector3.right * shoulderOffset - rot * Vector3.forward * aimDistance;
            transform.rotation = rot;
            return;
        }

        // Free camera
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxisRaw("Mouse X") * orbitSensitivity;
            pitch -= Input.GetAxisRaw("Mouse Y") * orbitSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        distance -= Input.GetAxis("Mouse ScrollWheel") * zoomSpeed;
        if (Input.GetKey(KeyCode.Q)) distance += keyZoomSpeed * Time.deltaTime;
        if (Input.GetKey(KeyCode.E)) distance -= keyZoomSpeed * Time.deltaTime;
        distance = Mathf.Clamp(distance, minDistance, maxDistance);

        Quaternion freeRot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + Vector3.up * heightOffset;

        transform.position = focus - freeRot * Vector3.forward * distance;
        transform.LookAt(focus);
    }

    // Aim mode: cursor hidden and locked to the center of the screen.
    // Free mode: cursor visible and free to move.
    void SetCursorForAim(bool aim)
    {
        Cursor.lockState = aim ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !aim;
    }

    void OnGUI()
    {
        if (!aimMode) return;

        if (whiteTex == null)
        {
            whiteTex = new Texture2D(1, 1);
            whiteTex.SetPixel(0, 0, Color.white);
            whiteTex.Apply();
        }

        float cx = Screen.width / 2f;
        float cy = Screen.height / 2f;
        int len = 14;
        int thick = 3;
        int gap = 6;

        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        DrawCross(cx, cy, len + 1, thick + 2, gap - 1);
        GUI.color = Color.white;
        DrawCross(cx, cy, len, thick, gap);
    }

    void DrawCross(float cx, float cy, int len, int thick, int gap)
    {
        GUI.DrawTexture(new Rect(cx - gap - len, cy - thick / 2f, len, thick), whiteTex);
        GUI.DrawTexture(new Rect(cx + gap, cy - thick / 2f, len, thick), whiteTex);
        GUI.DrawTexture(new Rect(cx - thick / 2f, cy - gap - len, thick, len), whiteTex);
        GUI.DrawTexture(new Rect(cx - thick / 2f, cy + gap, thick, len), whiteTex);
        GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1.5f, 3, 3), whiteTex);
    }
}