using UnityEngine;

public class AwareRootState : ISubState, IHasSubStateName
{
    private ZombieAIContext ctx;
    private ZombieHFSM parent;

    private SubStateMachine subFsm;
    private ChaseSubState chase;
    private AttackSubState attack;

    public string Name => "Aware";
    public string CurrentSubStateName => subFsm.Current != null ? subFsm.Current.Name : "None";

    public AwareRootState(ZombieAIContext ctx, ZombieHFSM parent)
    {
        this.ctx = ctx;
        this.parent = parent;

        subFsm = new SubStateMachine();
        chase = new ChaseSubState(ctx, this);
        attack = new AttackSubState(ctx, this);
    }

    public void Enter()
    {
        subFsm.ChangeState(chase);
    }

    public void Tick()
    {
        // If we haven’t seen the target for long enough, drop to Alerted (investigate last known pos).
        if (!ctx.canSeeTarget)
        {
            float unseen = Time.time - ctx.lastTimeSawTarget;
            if (unseen >= ctx.forgetTargetSeconds)
            {
                parent.ToAlerted();
                return;
            }
        }

        // Choose chase vs attack based on distance (and ideally LOS)
        float dist = DistanceToTarget();

        if (dist <= ctx.attackRange && ctx.canSeeTarget)
            subFsm.ChangeState(attack);
        else
            subFsm.ChangeState(chase);

        subFsm.Tick();
    }

    public void Exit() { }

    public void ToChase() => subFsm.ChangeState(chase);
    public void ToAttack() => subFsm.ChangeState(attack);

    private float DistanceToTarget()
    {
        if (ctx.target == null || ctx.loco.zombieTransform == null) return 999f;

        Vector3 a = ctx.loco.zombieTransform.position;
        Vector3 b = ctx.target.position;
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}