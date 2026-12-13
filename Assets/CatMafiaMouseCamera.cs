using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class CatMafiaMouseCamera : MonoBehaviour
{
    [SerializeField] Vector3 pivot = new Vector3(0f, 1.7f, -5f);
    [SerializeField] float orbitSensitivity = 0.14f;
    [SerializeField] float zoomSensitivity = 0.01f;
    [SerializeField] float minDistance = 6f;
    [SerializeField] float maxDistance = 34f;
    [SerializeField] float minPitch = -5f;
    [SerializeField] float maxPitch = 75f;

    float distance;
    float yaw;
    float pitch;

    void Start()
    {
        Vector3 offset = transform.position - pivot;
        distance = Mathf.Clamp(offset.magnitude, minDistance, maxDistance);
        yaw = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(Mathf.Asin(offset.y / Mathf.Max(distance, .001f)) * Mathf.Rad2Deg, minPitch, maxPitch);
        ApplyOrbit();
    }

    void LateUpdate()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.rightButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            yaw += delta.x * orbitSensitivity;
            pitch = Mathf.Clamp(pitch + delta.y * orbitSensitivity, minPitch, maxPitch);
        }

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > .01f)
            distance = Mathf.Clamp(distance - scroll * zoomSensitivity, minDistance, maxDistance);

        ApplyOrbit();
    }

    void ApplyOrbit()
    {
        float yawRadians = yaw * Mathf.Deg2Rad;
        float pitchRadians = pitch * Mathf.Deg2Rad;
        float horizontal = distance * Mathf.Cos(pitchRadians);
        transform.position = pivot + new Vector3(
            horizontal * Mathf.Sin(yawRadians),
            distance * Mathf.Sin(pitchRadians),
            horizontal * Mathf.Cos(yawRadians));
        transform.LookAt(pivot);
    }
}
