using UnityEngine;
using UnityEngine.AI;

public class ZombieAIContext
{
    public enum StimulusType
    {
        None,
        Sight,
        Noise
    }

    // Existing locomotion context (agent/animator/path budget/etc.)
    public ZombieLocomotionContext loco;

    [Header("Target")]
    public Transform target; // player

    [Header("Optimization")]
    public float activationDistance = 25f;
    public float perceptionTickRate = 0.10f;

    [Header("Sight (LOS)")]
    public float sightRange = 18f;
    [Range(0f, 360f)] public float fovDegrees = 110f;
    public float eyeHeight = 1.6f;
    public float targetHeight = 1.3f;

    // IMPORTANT: set this to things that BLOCK sight (Walls, LevelGeo, etc).
    // Do NOT include the Player layer in here.
    public LayerMask losBlockers = ~0;

    [Header("Alerted")]
    public float confirmSeconds = 0.15f;
    public float investigateSpeed = 1.8f;
    public float investigateGiveUpSeconds = 6f;
    public float investigateArriveDistance = 1.25f;

    [Header("Aware")]
    public float chaseSpeed = 3.5f;
    public float chaseRepathInterval = 0.35f;
    public float chaseRepathMoveThreshold = 0.75f;
    public float forgetTargetSeconds = 1.25f;

    [Header("Combat")]
    public float attackRange = 1.6f;
    public float attackCooldownSeconds = 1.1f;
    public string attackTriggerName = "Attack";

    // Runtime perception memory (used by states)
    public bool canSeeTarget { get; private set; }
    public float lastTimeSawTarget { get; private set; } = -999f;
    public Vector3 lastKnownTargetPos { get; private set; }

    // Stimulus hook (Sight + Noise)
    public bool hasStimulus { get; private set; }
    public Vector3 stimulusPos { get; private set; }
    public float lastStimulusTime { get; private set; } = -999f;
    public StimulusType lastStimulusType { get; private set; } = StimulusType.None;

    // NEW: building/floor context for the last stimulus (mainly Noise).
    public BuildingMarker stimulusBuilding { get; private set; }
    public int stimulusFloor { get; private set; } = int.MinValue;

    private float nextPerceptionTime;

    // Helps prevent stale "sight stimulus" from being consumed later (old bounce bug vibe).
    private const float stimulusMaxAgeSeconds = 0.50f;

    // Noise behavior defaults
    private const float noiseDefaultGoalRadius = 10f; // within 10m of sound origin
    private const float buildingDetectRadius = 0.20f; // tiny overlap to find floor trigger at the noise point

    public bool RecentlyStimulated(float seconds)
    {
        return Time.time - lastStimulusTime <= seconds;
    }

    // Default = sight stimulus (keeps your current code working)
    public void RegisterStimulus(Vector3 worldPos)
    {
        RegisterStimulus(worldPos, StimulusType.Sight);
    }

    public void RegisterStimulus(Vector3 worldPos, StimulusType type)
    {
        hasStimulus = true;
        stimulusPos = worldPos;
        lastKnownTargetPos = worldPos;

        lastStimulusTime = Time.time;
        lastStimulusType = type;

        // Clear any building context so old noise context can't "stick" across states.
        stimulusBuilding = null;
        stimulusFloor = int.MinValue;
    }

    public void RegisterNoiseStimulus(Vector3 noiseOrigin, float navSampleRadius = 3f)
    {
        // Try to figure out "where" the sound happened (building + floor).
        BuildingMarker b;
        int floor;
        TryDetectBuildingFloor(noiseOrigin, out b, out floor);

        stimulusBuilding = b;
        stimulusFloor = floor;

        // Prefer an interior point on the correct floor when inside buildings.
        Vector3 dest = noiseOrigin;
        bool usedBuildingPoint = false;

        if (stimulusBuilding != null && stimulusBuilding.wanderPoints != null && stimulusFloor != int.MinValue)
        {
            Vector3 p;
            if (stimulusBuilding.wanderPoints.TryGetRandomPointOnFloorNear(stimulusFloor, noiseOrigin, noiseDefaultGoalRadius, out p) ||
                stimulusBuilding.wanderPoints.TryGetRandomPointOnFloor(stimulusFloor, out p))
            {
                dest = p;
                usedBuildingPoint = true;
            }
        }

        // Snap to navmesh so the agent can actually reach something sane.
        NavMeshHit hit;
        if (NavMesh.SamplePosition(dest, out hit, navSampleRadius, NavMesh.AllAreas))
        {
            dest = hit.position;
        }
        else if (!usedBuildingPoint)
        {
            // Fallback: if origin wasn't on navmesh, try snapping the origin anyway.
            if (NavMesh.SamplePosition(noiseOrigin, out hit, navSampleRadius, NavMesh.AllAreas))
                dest = hit.position;
        }

        hasStimulus = true;
        stimulusPos = noiseOrigin;
        lastKnownTargetPos = dest;

        lastStimulusTime = Time.time;
        lastStimulusType = StimulusType.Noise;
    }

    public bool ConsumeStimulus()
    {
        if (!hasStimulus) return false;

        // If the stimulus is old, drop it instead of letting it trigger later.
        if (Time.time - lastStimulusTime > stimulusMaxAgeSeconds)
        {
            hasStimulus = false;
            return false;
        }

        hasStimulus = false;
        return true;
    }

    /// <summary>
    /// Call once per frame from ZombieBrain BEFORE ticking the HFSM.
    /// </summary>
    public void TickPerception(bool force)
    {
        if (loco == null || loco.zombieTransform == null) return;

        if (target == null)
        {
            canSeeTarget = false;
            return;
        }

        if (Time.time < nextPerceptionTime) return;
        nextPerceptionTime = Time.time + Mathf.Max(0.02f, perceptionTickRate);

        Vector3 zombiePos = loco.zombieTransform.position;
        Vector3 targetPos = target.position;

        float distSqr = (targetPos - zombiePos).sqrMagnitude;

        float activationSqr = activationDistance * activationDistance;
        if (!force && distSqr > activationSqr)
        {
            canSeeTarget = false;
            return;
        }

        bool los = HasLineOfSight(targetPos);
        canSeeTarget = los;

        if (los)
        {
            lastTimeSawTarget = Time.time;
            lastKnownTargetPos = targetPos;

            RegisterStimulus(targetPos, StimulusType.Sight);
        }
        else
        {
            if (lastStimulusType == StimulusType.Sight)
                hasStimulus = false;
        }
    }

    private bool HasLineOfSight(Vector3 targetWorldPos)
    {
        Vector3 eyePos = loco.zombieTransform.position + Vector3.up * eyeHeight;
        Vector3 aimPos = targetWorldPos + Vector3.up * targetHeight;

        Vector3 toTarget = aimPos - eyePos;
        float dist = toTarget.magnitude;

        if (dist > sightRange) return false;
        if (dist < 0.001f) return true;

        Vector3 flatTo = new Vector3(toTarget.x, 0f, toTarget.z);
        if (flatTo.sqrMagnitude < 0.0001f) return true;

        Vector3 forward = loco.zombieTransform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;

        float angle = Vector3.Angle(forward.normalized, flatTo.normalized);
        if (angle > fovDegrees * 0.5f) return false;

        Vector3 dir = toTarget / dist;
        if (Physics.Raycast(eyePos, dir, dist, losBlockers, QueryTriggerInteraction.Ignore))
            return false;

        return true;
    }

    public void StampTargetSeen(Vector3 worldPos)
    {
        lastKnownTargetPos = worldPos;
        lastTimeSawTarget = Time.time;
        lastStimulusTime = Time.time;
        canSeeTarget = true;
    }

    public bool IsTargetUnobscuredWithin(float meters)
    {
        if (target == null || loco == null || loco.zombieTransform == null)
            return false;

        Vector3 eyePos = loco.zombieTransform.position + Vector3.up * eyeHeight;
        Vector3 aimPos = target.position + Vector3.up * targetHeight;

        Vector3 toTarget = aimPos - eyePos;
        float dist = toTarget.magnitude;

        if (dist > meters) return false;
        if (dist < 0.001f) return true;

        Vector3 dir = toTarget / dist;

        if (Physics.Raycast(eyePos, dir, dist, losBlockers, QueryTriggerInteraction.Ignore))
            return false;

        return true;
    }

    public bool IsPointUnobscuredWithin(Vector3 point, float meters)
    {
        if (loco == null || loco.zombieTransform == null)
            return false;

        Vector3 eyePos = loco.zombieTransform.position + Vector3.up * eyeHeight;
        Vector3 aimPos = point + Vector3.up * 0.25f;

        Vector3 toPoint = aimPos - eyePos;
        float dist = toPoint.magnitude;

        if (dist > meters) return false;
        if (dist < 0.001f) return true;

        Vector3 dir = toPoint / dist;

        if (Physics.Raycast(eyePos, dir, dist, losBlockers, QueryTriggerInteraction.Ignore))
            return false;

        return true;
    }

    // Detect the BuildingFloorTrigger (if any) that contains this position.
    private bool TryDetectBuildingFloor(Vector3 worldPos, out BuildingMarker building, out int floorIndex)
    {
        building = null;
        floorIndex = int.MinValue;

        Collider[] hits = Physics.OverlapSphere(worldPos, buildingDetectRadius, ~0, QueryTriggerInteraction.Collide);
        if (hits == null || hits.Length == 0) return false;

        float bestSqr = float.PositiveInfinity;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i];
            if (c == null) continue;

            BuildingFloorTrigger floorTrigger = c.GetComponent<BuildingFloorTrigger>();
            if (floorTrigger == null) floorTrigger = c.GetComponentInParent<BuildingFloorTrigger>();
            if (floorTrigger == null) continue;

            Vector3 closest = c.ClosestPoint(worldPos);
            float sqr = (closest - worldPos).sqrMagnitude;

            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                building = floorTrigger.building;
                floorIndex = floorTrigger.floorIndex;
            }
        }

        return building != null;
    }
}
