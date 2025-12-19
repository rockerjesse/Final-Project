using UnityEngine;

public class ChaseSubState : ISubState
{
    private ZombieAIContext ctx;
    private AwareRootState parent;

    private float nextRepathTime;
    private Vector3 lastChasePos;

    public string Name => "Chase";

    public ChaseSubState(ZombieAIContext ctx, AwareRootState parent)
    {
        this.ctx = ctx;
        this.parent = parent;
    }

    public void Enter()
    {
        var agent = ctx.loco.agent;
        if (agent != null)
        {
            agent.isStopped = false;
            agent.speed = ctx.chaseSpeed;
        }

        nextRepathTime = 0f;
        lastChasePos = new Vector3(999f, 999f, 999f);

        TryUpdateDestination(force: true);
    }

    public void Tick()
    {
        TryUpdateDestination(force: false);
    }

    public void Exit() { }

    private void TryUpdateDestination(bool force)
    {
        var agent = ctx.loco.agent;
        if (agent == null || !agent.isOnNavMesh) return;

        if (!force && Time.time < nextRepathTime) return;
        nextRepathTime = Time.time + Mathf.Max(0.05f, ctx.chaseRepathInterval);

        Vector3 goal = ctx.lastKnownTargetPos;

        // If target hasn’t moved much since last destination, don’t recalc path.
        if (!force)
        {
            float moved = (goal - lastChasePos).magnitude;
            if (moved < ctx.chaseRepathMoveThreshold) return;
        }

        lastChasePos = goal;
        agent.SetDestination(goal);
    }
}