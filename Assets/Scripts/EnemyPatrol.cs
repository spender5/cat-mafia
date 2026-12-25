using UnityEngine;

public class EnemyPatrol : MonoBehaviour
{
    public float patrolDistance = 3f;
    public float speed = 1.5f;
    public float turnSpeed = 8f;
    public float edgeMargin = 0.8f;

    private FightZone zone;
    private Vector3 pointA;
    private Vector3 pointB;
    private Vector3 target;

    void Awake()
    {
        zone = FindFirstObjectByType<FightZone>();
    }

    // Runs every time the enemy is activated, including after a revive
    void OnEnable()
    {
        pointA = transform.position;
        pointB = ClampToZone(pointA + transform.right * patrolDistance);
        target = pointB;
    }

    void Update()
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;

        // Reached the current point: switch to the other one
        if (toTarget.magnitude < 0.1f)
        {
            Flip();
            toTarget = target - transform.position;
            toTarget.y = 0f;
        }

        Vector3 dir = toTarget.normalized;
        Vector3 next = transform.position + dir * speed * Time.deltaTime;

        // The next step would leave the circle: turn around and keep walking
        if (!IsInside(next))
        {
            Flip();
            dir = (target - transform.position);
            dir.y = 0f;
            dir.Normalize();
            next = transform.position + dir * speed * Time.deltaTime;
        }

        transform.position = next;

        Quaternion lookRot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, turnSpeed * Time.deltaTime);
    }

    void Flip()
    {
        target = (target == pointA) ? pointB : pointA;
    }

    bool IsInside(Vector3 p)
    {
        if (zone == null) return true;

        Vector3 c = zone.transform.position;
        Vector3 off = p - c;
        off.y = 0f;

        return off.magnitude <= zone.Radius - edgeMargin;
    }

    // Pulls a starting point back inside the circle
    Vector3 ClampToZone(Vector3 p)
    {
        if (zone == null) return p;

        Vector3 c = zone.transform.position;
        Vector3 off = p - c;
        off.y = 0f;

        float max = zone.Radius - edgeMargin;
        if (off.magnitude > max)
            off = off.normalized * max;

        return new Vector3(c.x + off.x, p.y, c.z + off.z);
    }
}