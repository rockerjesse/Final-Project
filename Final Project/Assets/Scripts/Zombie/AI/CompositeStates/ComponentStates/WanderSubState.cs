using UnityEngine;
using UnityEngine.AI;

public class WanderSubState : ISubState
{
    private ZombieLocomotionContext ctx;
    private LocomotionState parent;

    // Enforce that we don't pick a wander target too close.
    private float minWanderDistance = 2.0f;

    // Reuse path object (no allocations)
    private NavMeshPath reusablePath;

    // Prevent spamming repicks if something goes wrong
    private float nextRepathTime;

    public string Name => "Wander";

    public WanderSubState(ZombieLocomotionContext ctx, LocomotionState parent)
    {
        this.ctx = ctx;
        this.parent = parent;

        reusablePath = new NavMeshPath();
    }

    public void Enter()
    {
        if (ctx.agent == null) return;

        ctx.agent.isStopped = false;
        ctx.agent.speed = ctx.walkSpeed;

        nextRepathTime = 0f;

        PickNewDestination();
    }

    public void Tick()
    {
        if (ctx.agent == null) return;

        // ONLY allow Wander -> Idle when we've reached the destination.
        if (!ctx.agent.pathPending && ctx.agent.hasPath && ctx.agent.remainingDistance <= 0.5f)
        {
            parent.ToIdle();
            return;
        }

        // If we have no valid path, try to pick a new destination (but don't spam every frame).
        if (!ctx.agent.pathPending && (!ctx.agent.hasPath || ctx.agent.pathStatus != NavMeshPathStatus.PathComplete))
        {
            if (Time.time >= nextRepathTime)
            {
                nextRepathTime = Time.time + 0.5f;
                PickNewDestination();
            }
        }
    }

    public void Exit()
    {
        // no-op
    }

    private void PickNewDestination()
    {
        if (ctx.agent == null) return;
        if (!ctx.agent.isOnNavMesh) return;

        // Budget gate: if we can't afford a path request, do nothing this tick.
        if (!ctx.TryConsumePathRequest())
            return;

        // 1) Try building/floor wander points first (if we're inside a building).
        if (TryPickFromWanderPoints())
            return;

        // 2) Otherwise fallback to outdoor random wander (biased forward 120 deg).
        PickRandomNearby();
    }

    private bool TryPickFromWanderPoints()
    {
        if (ctx.locationTracker == null) return false;

        var wp = ctx.locationTracker.wanderPoints;
        if (wp == null) return false;

        int currentFloor = ctx.locationTracker.currentFloor;
        if (currentFloor == int.MinValue) return false;

        Vector3 target = Vector3.zero;   // <-- fixes CS0165
        bool gotTarget = false;

        bool tryOtherFloor = Random.value < ctx.chancePickOtherFloor;

        if (tryOtherFloor)
            gotTarget = wp.TryGetRandomPointDifferentFloor(currentFloor, out target);

        if (!gotTarget)
            gotTarget = wp.TryGetRandomPointOnFloor(currentFloor, out target);

        if (!gotTarget)
            return false;

        // Snap to navmesh so the point doesn't need perfect Y.
        NavMeshHit hit;
        if (NavMesh.SamplePosition(target, out hit, ctx.wanderPointSnapRadius, NavMesh.AllAreas))
            target = hit.position;

        if (ctx.agent.CalculatePath(target, reusablePath) &&
            reusablePath.status == NavMeshPathStatus.PathComplete)
        {
            ctx.agent.SetPath(reusablePath);
            return true;
        }

        return false;
    }


    private void PickRandomNearby()
    {
        Vector3 origin = ctx.zombieTransform.position;

        float minDist = Mathf.Max(minWanderDistance, ctx.agent.stoppingDistance + 0.5f);
        float maxDist = Mathf.Max(minDist + 0.25f, ctx.wanderRadius);

        const int maxTries = 20;

        // Favor forward arc first (120 degrees total = +/- 60 degrees)
        int forwardTries = 14;
        Vector3 forward = ctx.zombieTransform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        forward.Normalize();

        for (int i = 0; i < maxTries; i++)
        {
            Vector3 dir;

            if (i < forwardTries)
            {
                float angle = Random.Range(-60f, 60f);
                dir = Quaternion.AngleAxis(angle, Vector3.up) * forward;
            }
            else
            {
                Vector2 dir2 = Random.insideUnitCircle.normalized;
                if (dir2.sqrMagnitude < 0.0001f) continue;
                dir = new Vector3(dir2.x, 0f, dir2.y);
            }

            float r = Random.Range(minDist, maxDist);
            Vector3 candidate = origin + dir * r;

            NavMeshHit hit;
            if (NavMesh.SamplePosition(candidate, out hit, 1.5f, NavMesh.AllAreas))
            {
                if (Vector3.Distance(origin, hit.position) < minDist)
                    continue;

                if (ctx.agent.CalculatePath(hit.position, reusablePath) &&
                    reusablePath.status == NavMeshPathStatus.PathComplete)
                {
                    ctx.agent.SetPath(reusablePath);
                    return;
                }
            }
        }

        // Fallback: forward minDist, larger snap radius
        Vector3 fallback = origin + (ctx.zombieTransform.forward * minDist);

        NavMeshHit fallbackHit;
        if (NavMesh.SamplePosition(fallback, out fallbackHit, 4f, NavMesh.AllAreas))
        {
            if (ctx.agent.CalculatePath(fallbackHit.position, reusablePath) &&
                reusablePath.status == NavMeshPathStatus.PathComplete)
            {
                ctx.agent.SetPath(reusablePath);
            }
        }
    }
}
