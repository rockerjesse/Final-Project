using UnityEngine;

public class IdleSubState : ISubState
{
    private ZombieLocomotionContext ctx;
    private LocomotionState parent;

    private float timer;
    private float nextDecisionTime;

    private static readonly int TurnLeftHash = Animator.StringToHash("TurnLeft");
    private static readonly int TurnRightHash = Animator.StringToHash("TurnRight");

    public string Name => "Idle";

    public IdleSubState(ZombieLocomotionContext ctx, LocomotionState parent)
    {
        this.ctx = ctx;
        this.parent = parent;

        ResetDecisionTimer();
    }

    public void Enter()
    {
        ResetDecisionTimer();

        if (ctx.agent != null)
        {
            ctx.agent.isStopped = true;
            ctx.agent.velocity = Vector3.zero;

            // Important: clear any old path so "wander" doesn't resume stale destinations.
            ctx.agent.ResetPath();
        }
    }

    public void Tick()
    {
        timer += Time.deltaTime;

        if (timer < nextDecisionTime)
            return;

        int roll = Random.Range(0, 100); // 0..99

        // 0-14   = Wander (15%)
        // 15-64  = Stay Idle (50%)
        // 65-99  = Turn L/R (35%)
        if (roll < 15)
        {
            if (ctx.CanRequestPathNow())
            {
                parent.ToWander();
                return;
            }

            // Budget says no: just stay idle and try again later
            ResetDecisionTimer();
            return;
        }
        else if (roll < 65)
        {
            // Stay idle
            ResetDecisionTimer();
            return;
        }
        else
        {
            // Turn
            if (ctx.animator != null)
            {
                if (Random.Range(0, 2) == 0) ctx.animator.SetTrigger(TurnLeftHash);
                else ctx.animator.SetTrigger(TurnRightHash);
            }

            ResetDecisionTimer();
            return;
        }
    }


    public void Exit() { }

    private void ResetDecisionTimer()
    {
        timer = 0f;

        float min = Mathf.Max(0.25f, ctx.idleSeconds * 0.75f);
        float max = Mathf.Max(min, ctx.idleSeconds * 1.25f);

        nextDecisionTime = Random.Range(min, max);
    }
}
