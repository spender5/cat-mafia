using UnityEngine;

public sealed class CatMafiaChair : MonoBehaviour
{
    [SerializeField] Transform seatPoint;
    void Awake()
    {
        if (seatPoint) return;
        var point = new GameObject("Cat Seat Point");
        point.transform.SetParent(transform, false);
        point.transform.localPosition = new Vector3(0, .55f, 0);
        seatPoint = point.transform;
    }
    public Transform SeatPoint => seatPoint ? seatPoint : transform;
    public CatMafiaCustomer Occupant { get; private set; }
    public bool IsOccupied => Occupant != null;

    public bool Reserve(CatMafiaCustomer customer)
    {
        if (Occupant && Occupant != customer) return false;
        Occupant = customer;
        return true;
    }
    public void Release(CatMafiaCustomer customer) { if (Occupant == customer) Occupant = null; }
}


