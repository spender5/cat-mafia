using System.Collections.Generic;
using UnityEngine;

public sealed class CatMafiaRoundTable : MonoBehaviour
{
    [SerializeField] float seatSearchRadius = 2.55f;
    readonly List<CatMafiaChair> nearbyChairs = new List<CatMafiaChair>();
    static readonly Vector3 Up = Vector3.up;

    public List<CatMafiaChair> GetFreeGroup()
    {
        nearbyChairs.Clear();
        foreach (var chair in FindObjectsByType<CatMafiaChair>())
        {
            if (!chair) continue;
            if (chair.RoundTable != this) continue;
            var offset = chair.transform.position - transform.position;
            offset = Vector3.ProjectOnPlane(offset, Up);
            if (offset.sqrMagnitude <= seatSearchRadius * seatSearchRadius) nearbyChairs.Add(chair);
        }

        nearbyChairs.Sort((a, b) =>
        {
            float angleA = Mathf.Atan2(a.transform.position.z - transform.position.z, a.transform.position.x - transform.position.x);
            float angleB = Mathf.Atan2(b.transform.position.z - transform.position.z, b.transform.position.x - transform.position.x);
            return angleA.CompareTo(angleB);
        });

        var group = new List<CatMafiaChair>(4);
        foreach (var chair in nearbyChairs)
        {
            if (chair.IsOccupied) continue;
            group.Add(chair);
            if (group.Count == 4) break;
        }
        return group.Count == 4 ? group : new List<CatMafiaChair>();
    }

    public void RegisterSeats()
    {
        var tables = FindObjectsByType<CatMafiaRoundTable>();
        foreach (var chair in FindObjectsByType<CatMafiaChair>())
        {
            CatMafiaRoundTable nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (var table in tables)
            {
                if (!table) continue;
                float distance = table.SeatDistanceSquared(chair.transform.position);
                if (distance >= nearestDistance) continue;
                nearest = table;
                nearestDistance = distance;
            }
            chair.SetRoundTable(nearest);
        }
    }

    public float SeatDistanceSquared(Vector3 position)
    {
        var offset = Vector3.ProjectOnPlane(position - transform.position, Up);
        return offset.sqrMagnitude <= seatSearchRadius * seatSearchRadius ? offset.sqrMagnitude : float.PositiveInfinity;
    }
}
