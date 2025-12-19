using System.Collections.Generic;
using UnityEngine;

public class BuildingWanderPoints : MonoBehaviour
{
    private readonly Dictionary<int, Transform[]> pointsByFloor = new Dictionary<int, Transform[]>();
    private readonly List<int> floorKeys = new List<int>();

    private void Awake()
    {
        CachePoints();
    }

    private void CachePoints()
    {
        pointsByFloor.Clear();
        floorKeys.Clear();

        WanderPoint[] points = GetComponentsInChildren<WanderPoint>(true);

        Dictionary<int, List<Transform>> temp = new Dictionary<int, List<Transform>>();

        for (int i = 0; i < points.Length; i++)
        {
            int floor = points[i].floorIndex;

            if (!temp.TryGetValue(floor, out List<Transform> list))
            {
                list = new List<Transform>(8);
                temp.Add(floor, list);
                floorKeys.Add(floor);
            }

            list.Add(points[i].transform);
        }

        for (int i = 0; i < floorKeys.Count; i++)
        {
            int floor = floorKeys[i];
            pointsByFloor[floor] = temp[floor].ToArray();
        }
    }

    public bool TryGetRandomPointOnFloor(int floorIndex, out Vector3 position)
    {
        position = Vector3.zero;

        if (!pointsByFloor.TryGetValue(floorIndex, out Transform[] points)) return false;
        if (points == null || points.Length == 0) return false;

        int idx = Random.Range(0, points.Length);
        position = points[idx].position;
        return true;
    }

    // NEW: Prefer points within maxDistance of nearWorldPos (no allocations).
    public bool TryGetRandomPointOnFloorNear(int floorIndex, Vector3 nearWorldPos, float maxDistance, out Vector3 position)
    {
        position = Vector3.zero;

        if (!pointsByFloor.TryGetValue(floorIndex, out Transform[] points)) return false;
        if (points == null || points.Length == 0) return false;

        float maxDistSqr = maxDistance * maxDistance;

        int chosenIndex = -1;
        int candidateCount = 0;

        for (int i = 0; i < points.Length; i++)
        {
            Transform t = points[i];
            if (t == null) continue;

            Vector3 d = t.position - nearWorldPos;
            d.y = 0f; // XZ only

            if (d.sqrMagnitude > maxDistSqr) continue;

            candidateCount++;
            if (Random.Range(0, candidateCount) == 0)
                chosenIndex = i;
        }

        if (chosenIndex < 0) return false;

        position = points[chosenIndex].position;
        return true;
    }

    public bool TryGetRandomPointDifferentFloor(int currentFloor, out Vector3 position)
    {
        position = Vector3.zero;

        if (floorKeys.Count <= 1) return false;

        for (int tries = 0; tries < 6; tries++)
        {
            int keyIndex = Random.Range(0, floorKeys.Count);
            int floor = floorKeys[keyIndex];
            if (floor == currentFloor) continue;

            return TryGetRandomPointOnFloor(floor, out position);
        }

        return false;
    }
}
