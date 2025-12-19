using UnityEngine;

public class BuildingMarker : MonoBehaviour
{
    public int buildingId = 0;
    public BuildingWanderPoints wanderPoints;

    private void Awake()
    {
        if (wanderPoints == null)
            wanderPoints = GetComponentInChildren<BuildingWanderPoints>();
    }
}
