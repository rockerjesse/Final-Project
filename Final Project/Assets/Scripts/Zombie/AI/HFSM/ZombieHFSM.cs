using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Root HFSM:
/// Unaware (Locomotion) -> Alerted (Investigate) -> Aware (Chase/Attack)
/// </summary>
public class ZombieHFSM
{
    private ZombieAIContext ctx;

    private SubStateMachine rootFsm;

    private UnawareRootState unaware;
    private AlertedRootState alerted;
    private AwareRootState aware;

    public string CurrentRootStateName => rootFsm.Current != null ? rootFsm.Current.Name : "None";
    public string CurrentLeafStateName
    {
        get
        {
            // Optional: gives more detail when root has its own sub-fsm.
            if (rootFsm.Current is IHasSubStateName sub) return sub.CurrentSubStateName;
            return "None";
        }
    }

    public ZombieHFSM(ZombieAIContext ctx)
    {
        this.ctx = ctx;

        rootFsm = new SubStateMachine();

        // Create once (no per-frame allocations)
        unaware = new UnawareRootState(ctx, this);
        alerted = new AlertedRootState(ctx, this);
        aware = new AwareRootState(ctx, this);
    }

    public void Enter()
    {
        rootFsm.ChangeState(unaware);
    }

    public void Tick()
    {
        rootFsm.Tick();
    }

    // Root transitions
    public void ToUnaware() => rootFsm.ChangeState(unaware);
    public void ToAlerted() => rootFsm.ChangeState(alerted);
    public void ToAware() => rootFsm.ChangeState(aware);
}