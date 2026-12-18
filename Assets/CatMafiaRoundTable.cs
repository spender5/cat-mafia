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
            if (chair.IsOccupied) return new List<CatMafiaChair>();
            group.Add(chair);
        }
        return group.Count == 4 ? group : new List<CatMafiaChair>();
    }

    public void RegisterSeats()
    {
        foreach (var chair in FindObjectsByType<CatMafiaChair>())
        {
            var offset = Vector3.ProjectOnPlane(chair.transform.position - transform.position, Up);
            if (offset.sqrMagnitude <= seatSearchRadius * seatSearchRadius) chair.SetRoundTable(this);
        }
    }
}
