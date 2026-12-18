using UnityEngine;

public sealed class CatMafiaChair : MonoBehaviour
{
    [SerializeField] Transform seatPoint;
    public CatMafiaRoundTable RoundTable { get; private set; }
    void Awake()
    {
        if (seatPoint) return;
        var point = new GameObject("Cat Seat Point");
        point.transform.SetParent(transform, true);
        var renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            point.transform.position = new Vector3(bounds.center.x, bounds.max.y + .035f, bounds.center.z);
        }
        else point.transform.position = transform.TransformPoint(new Vector3(0, .55f, 0));
        seatPoint = point.transform;
    }
    public Transform SeatPoint => seatPoint ? seatPoint : transform;
    public Vector3 CustomerRootPoint
    {
        get
        {
            var point = SeatPoint.position;
            point.y = transform.position.y;
            return point;
        }
    }
    public CatMafiaCustomer Occupant { get; private set; }
    public bool IsOccupied => Occupant != null;

    public void SetRoundTable(CatMafiaRoundTable table) { RoundTable = table; }

    public bool Reserve(CatMafiaCustomer customer)
    {
        if (Occupant && Occupant != customer) return false;
        Occupant = customer;
        return true;
    }
    public void Release(CatMafiaCustomer customer) { if (Occupant == customer) Occupant = null; }
}


