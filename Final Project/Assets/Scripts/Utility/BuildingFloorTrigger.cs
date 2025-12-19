using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BuildingFloorTrigger : MonoBehaviour
{
    public BuildingMarker building;
    public int floorIndex = 0;

    private void Awake()
    {
        // Auto-find building marker on the prefab root
        if (building == null)
            building = GetComponentInParent<BuildingMarker>();

        // Safety: ensure this collider is a trigger
        Collider c = GetComponent<Collider>();
        c.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        ZombieLocationTracker tracker = FindTracker(other);
        if (tracker == null) return;

        tracker.SetLocation(building, floorIndex);
    }

    private void OnTriggerExit(Collider other)
    {
        ZombieLocationTracker tracker = FindTracker(other);
        if (tracker == null) return;

        tracker.ClearLocation(building, floorIndex);
    }

    private ZombieLocationTracker FindTracker(Collider other)
    {
        // Prefer attached rigidbody (more reliable when child colliders exist)
        Rigidbody rb = other.attachedRigidbody;
        if (rb != null)
            return rb.GetComponent<ZombieLocationTracker>();

        return other.GetComponentInParent<ZombieLocationTracker>();
    }
}
