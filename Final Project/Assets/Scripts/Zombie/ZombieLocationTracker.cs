using UnityEngine;

public class ZombieLocationTracker : MonoBehaviour
{
    public BuildingMarker currentBuilding { get; private set; }
    public int currentFloor { get; private set; } = int.MinValue;

    public BuildingWanderPoints wanderPoints
    {
        get
        {
            if (currentBuilding == null) return null;
            return currentBuilding.wanderPoints;
        }
    }

    public void SetLocation(BuildingMarker building, int floorIndex)
    {
        currentBuilding = building;
        currentFloor = floorIndex;
    }

    public void ClearLocation(BuildingMarker building, int floorIndex)
    {
        // Only clear if we're clearing the location we believe we're in
        if (currentBuilding == building && currentFloor == floorIndex)
        {
            currentBuilding = null;
            currentFloor = int.MinValue;
        }
    }
}
