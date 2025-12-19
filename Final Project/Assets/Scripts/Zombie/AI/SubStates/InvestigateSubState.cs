using UnityEngine;
using UnityEngine.AI;

public class InvestigateSubState : ISubState
{
    private ZombieAIContext ctx;

    private float giveUpTime;
    private float nextRepathTime;

    public bool IsFinished { get; private set; }
    public string Name => "Investigate";

    private float enterTime;
    private const float minInvestigateSeconds = 0.25f;

    // Re-pick destination when this changes
    private float handledStimulusTime = -999f;

    // Current goal we are walking toward
    private Vector3 currentGoal;

    // Noise destination behavior
    private const float noiseGoalRadius = 10f;   // within 10m of sound origin
    private const float navSampleRadius = 3f;    // how far SamplePosition can snap
    private readonly NavMeshPath reusablePath = new NavMeshPath();

    public InvestigateSubState(ZombieAIContext ctx)
    {
        this.ctx = ctx;
    }

    public void Enter()
    {
        IsFinished = false;
        enterTime = Time.time;

        if (ctx.loco.agent != null)
        {
            ctx.loco.agent.isStopped = false;
            ctx.loco.agent.speed = ctx.investigateSpeed;
        }

        giveUpTime = Time.time + Mathf.Max(0.25f, ctx.investigateGiveUpSeconds);
        nextRepathTime = 0f;

        handledStimulusTime = -999f;
        PickAndSetDestinationForCurrentStimulus();
    }

    public void Tick()
    {
        var agent = ctx.loco.agent;
        if (agent == null || !agent.isOnNavMesh)
        {
            IsFinished = true;
            return;
        }

        bool minTimePassed = (Time.time - enterTime) >= minInvestigateSeconds;

        if (minTimePassed && !agent.pathPending && agent.hasPath && agent.remainingDistance <= ctx.investigateArriveDistance)
        {
            IsFinished = true;
            return;
        }

        bool isNoise = ctx.lastStimulusType == ZombieAIContext.StimulusType.Noise;

        if (Mathf.Abs(ctx.lastStimulusTime - handledStimulusTime) > 0.0001f)
        {
            PickAndSetDestinationForCurrentStimulus();
        }

        if (Time.time >= giveUpTime)
        {
            if (!isNoise)
            {
                IsFinished = true;
                return;
            }
            else
            {
                giveUpTime = Time.time + Mathf.Max(0.25f, ctx.investigateGiveUpSeconds);
            }
        }

        if (Time.time >= nextRepathTime)
        {
            nextRepathTime = Time.time + 0.5f;
            TrySetDestination(currentGoal);
        }
    }

    public void Exit() { }

    private void PickAndSetDestinationForCurrentStimulus()
    {
        handledStimulusTime = ctx.lastStimulusTime;

        if (ctx.lastStimulusType == ZombieAIContext.StimulusType.Noise)
        {
            Vector3 origin = ctx.stimulusPos;
            Vector3 picked;

            // Prefer a point on the building/floor (if the noise happened inside one)
            if (TryPickBuildingFloorPathableNear(origin, out picked))
            {
                currentGoal = picked;
                TrySetDestination(currentGoal);
                return;
            }

            // Otherwise: random pathable within 10m of the sound origin
            if (TryPickRandomPathableNear(origin, noiseGoalRadius, out picked))
            {
                currentGoal = picked;
                TrySetDestination(currentGoal);
                return;
            }

            currentGoal = ctx.lastKnownTargetPos;
            TrySetDestination(currentGoal);
            return;
        }

        currentGoal = ctx.lastKnownTargetPos;
        TrySetDestination(currentGoal);
    }

    private bool TryPickBuildingFloorPathableNear(Vector3 noiseOrigin, out Vector3 result)
    {
        result = noiseOrigin;

        var agent = ctx.loco.agent;
        if (agent == null || !agent.isOnNavMesh) return false;

        BuildingMarker building = ctx.stimulusBuilding;
        if (building == null) return false;

        BuildingWanderPoints points = building.wanderPoints;
        if (points == null) return false;

        int floor = ctx.stimulusFloor;
        if (floor == int.MinValue) return false;

        const int tries = 14;

        for (int i = 0; i < tries; i++)
        {
            Vector3 p;

            bool got =
                points.TryGetRandomPointOnFloorNear(floor, noiseOrigin, noiseGoalRadius, out p) ||
                points.TryGetRandomPointOnFloor(floor, out p);

            if (!got) return false;

            NavMeshHit hit;
            if (!NavMesh.SamplePosition(p, out hit, navSampleRadius, NavMesh.AllAreas))
                continue;

            if (agent.CalculatePath(hit.position, reusablePath) && reusablePath.status == NavMeshPathStatus.PathComplete)
            {
                result = hit.position;
                return true;
            }
        }

        return false;
    }

    private bool TryPickRandomPathableNear(Vector3 center, float radius, out Vector3 result)
    {
        result = center;

        var agent = ctx.loco.agent;
        if (agent == null || !agent.isOnNavMesh) return false;

        const int tries = 16;

        for (int i = 0; i < tries; i++)
        {
            Vector2 offset2D = Random.insideUnitCircle * radius;
            Vector3 candidate = new Vector3(center.x + offset2D.x, center.y, center.z + offset2D.y);

            NavMeshHit hit;
            if (!NavMesh.SamplePosition(candidate, out hit, navSampleRadius, NavMesh.AllAreas))
                continue;

            if (agent.CalculatePath(hit.position, reusablePath) && reusablePath.status == NavMeshPathStatus.PathComplete)
            {
                result = hit.position;
                return true;
            }
        }

        return false;
    }

    private void TrySetDestination(Vector3 worldPos)
    {
        var agent = ctx.loco.agent;
        if (agent == null || !agent.isOnNavMesh) return;

        agent.isStopped = false;
        agent.SetDestination(worldPos);
    }
}
