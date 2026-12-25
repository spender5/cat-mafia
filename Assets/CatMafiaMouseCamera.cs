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

    [Header("Room clamp")]
    [Tooltip("Keeps the orbit camera inside the tavern walls so the view never slips outside the building.")]
    [SerializeField] bool clampToRoom = true;
    [SerializeField] Vector3 roomMin = new Vector3(-8.9f, .35f, -14.2f);
    [SerializeField] Vector3 roomMax = new Vector3(8.9f, 12f, 4.9f);

    [Header("Follow (optional)")]
    [Tooltip("When set, the orbit pivot tracks this transform (e.g. the player) instead of the fixed pivot.")]
    [SerializeField] Transform followTarget;
    [SerializeField] Vector3 followPivotOffset = new Vector3(0f, 1.35f, 0f);
    [SerializeField] float followSharpness = 9f;

    float distance;
    float yaw;
    float pitch;
    Vector3 currentPivot;

    public void SetFollowTarget(Transform target, Vector3 offset, float sharpness)
    {
        followTarget = target;
        followPivotOffset = offset;
        followSharpness = Mathf.Max(.01f, sharpness);
    }

    Vector3 ResolvePivot()
    {
        return followTarget ? followTarget.position + followPivotOffset : pivot;
    }

    void Start()
    {
        currentPivot = ResolvePivot();
        Vector3 offset = transform.position - currentPivot;
        distance = Mathf.Clamp(offset.magnitude, minDistance, maxDistance);
        yaw = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(Mathf.Asin(offset.y / Mathf.Max(distance, .001f)) * Mathf.Rad2Deg, minPitch, maxPitch);
        ApplyOrbit();
    }

    void LateUpdate()
    {
        if (followTarget)
        {
            currentPivot = Vector3.Lerp(currentPivot, ResolvePivot(), 1f - Mathf.Exp(-followSharpness * Time.unscaledDeltaTime));
        }
        else
        {
            currentPivot = pivot;
        }

        var mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * orbitSensitivity;
                pitch = Mathf.Clamp(pitch + delta.y * orbitSensitivity, minPitch, maxPitch);
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > .01f)
                distance = Mathf.Clamp(distance - scroll * zoomSensitivity, minDistance, maxDistance);
        }

        ApplyOrbit();
    }

    void ApplyOrbit()
    {
        float effectivePitch = pitch;
        float allowed = distance;
        Vector3 dir = OrbitDirection(yaw, pitch);
        if (clampToRoom)
        {
            // If the wall is close behind the bartender, tilt the camera up over the room instead of
            // pulling it inside the cat's back. This keeps the view clean near the far tables.
            float bestAllowed = ClampRayToRoom(currentPivot, dir, distance);
            if (bestAllowed < 4.2f)
            {
                for (int i = 1; i <= 8; i++)
                {
                    float testPitch = Mathf.Min(maxPitch, pitch + i * 5f);
                    Vector3 testDir = OrbitDirection(yaw, testPitch);
                    float testAllowed = ClampRayToRoom(currentPivot, testDir, distance);
                    if (testAllowed > bestAllowed)
                    {
                        bestAllowed = testAllowed;
                        effectivePitch = testPitch;
                        dir = testDir;
                    }
                    if (testAllowed >= 4.2f) break;
                }
            }
            allowed = Mathf.Max(.6f, bestAllowed);
        }
        transform.position = currentPivot + dir * allowed;
        transform.LookAt(currentPivot);
    }

    static Vector3 OrbitDirection(float yawDegrees, float pitchDegrees)
    {
        float yawRadians = yawDegrees * Mathf.Deg2Rad;
        float pitchRadians = pitchDegrees * Mathf.Deg2Rad;
        float horizontal = Mathf.Cos(pitchRadians);
        return new Vector3(
            horizontal * Mathf.Sin(yawRadians),
            Mathf.Sin(pitchRadians),
            horizontal * Mathf.Cos(yawRadians)).normalized;
    }

    float ClampRayToRoom(Vector3 origin, Vector3 dir, float maxDistance)
    {
        float t = maxDistance;
        for (int axis = 0; axis < 3; axis++)
        {
            float d = dir[axis];
            if (d > .0001f) t = Mathf.Min(t, (roomMax[axis] - origin[axis]) / d);
            else if (d < -.0001f) t = Mathf.Min(t, (roomMin[axis] - origin[axis]) / d);
        }
        return Mathf.Clamp(t, 0f, maxDistance);
    }
}
