using UnityEngine;

public sealed class CatMafiaChair : MonoBehaviour
{
    [SerializeField] Transform seatPoint;
    public CatMafiaRoundTable RoundTable { get; private set; }

    public static bool IsChairCandidate(GameObject candidate)
    {
        if (!candidate || candidate.GetComponent<CatMafiaChair>()) return false;
        if (!HasChairLikeName(candidate.name)) return false;
        for (var parent = candidate.transform.parent; parent; parent = parent.parent)
            if (HasChairLikeName(parent.name)) return false;
        return candidate.GetComponentInChildren<Renderer>(true) != null;
    }

    static bool HasChairLikeName(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var words = value.ToLowerInvariant().Split(new[] { ' ', '_', '-', '(', ')', '[', ']', '.' }, System.StringSplitOptions.RemoveEmptyEntries);
        foreach (var word in words)
            if (word == "chair" || word == "stool") return true;
        return false;
    }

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
            var namedSeatBounds = new Bounds();
            bool hasNamedSeat = false;
            foreach (var renderer in renderers)
            {
                string partName = renderer.transform.name.ToLowerInvariant();
                if (!partName.Contains("seat") && !partName.Contains("cushion")) continue;
                if (!hasNamedSeat) { namedSeatBounds = renderer.bounds; hasNamedSeat = true; }
                else namedSeatBounds.Encapsulate(renderer.bounds);
            }
            float seatHeight = hasNamedSeat
                ? namedSeatBounds.max.y + .025f
                : HasChairLikeName(transform.name) && transform.name.ToLowerInvariant().Contains("chair")
                    ? bounds.min.y + bounds.size.y * .48f
                    : bounds.max.y + .035f;
            var seatBounds = hasNamedSeat ? namedSeatBounds : bounds;
            point.transform.position = new Vector3(seatBounds.center.x, seatHeight, seatBounds.center.z);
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


