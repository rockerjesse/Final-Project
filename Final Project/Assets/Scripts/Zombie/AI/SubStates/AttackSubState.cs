using UnityEngine;

public class AttackSubState : ISubState
{
    private ZombieAIContext ctx;
    private AwareRootState parent;

    private float nextAttackTime;

    public string Name => "Attack";

    public AttackSubState(ZombieAIContext ctx, AwareRootState parent)
    {
        this.ctx = ctx;
        this.parent = parent;
    }

    public void Enter()
    {
        var agent = ctx.loco.agent;
        if (agent != null)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.ResetPath();
        }

        nextAttackTime = Time.time;
        TryFaceTarget();
        TryTriggerAttack(); // optional “first swing” feel
    }

    public void Tick()
    {
        TryFaceTarget();

        // If we lost LOS, Aware will kick us back to Alerted soon.
        // If target stepped out of range, Aware switches us back to Chase.

        if (Time.time >= nextAttackTime)
        {
            TryTriggerAttack();
        }
    }

    public void Exit() { }

    private void TryFaceTarget()
    {
        if (ctx.loco.zombieTransform == null || ctx.target == null) return;

        Vector3 to = ctx.target.position - ctx.loco.zombieTransform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.0001f) return;

        Quaternion look = Quaternion.LookRotation(to.normalized);
        ctx.loco.zombieTransform.rotation = Quaternion.Slerp(ctx.loco.zombieTransform.rotation, look, 10f * Time.deltaTime);
    }

    private void TryTriggerAttack()
    {
        nextAttackTime = Time.time + Mathf.Max(0.05f, ctx.attackCooldownSeconds);

        // This is intentionally optional. If you don’t have an Attack trigger, nothing breaks.
        if (ctx.loco.animator != null && !string.IsNullOrEmpty(ctx.attackTriggerName))
        {
            ctx.loco.animator.SetTrigger(ctx.attackTriggerName);
        }
    }
}