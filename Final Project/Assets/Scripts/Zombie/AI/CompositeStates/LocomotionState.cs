public class LocomotionState
{
    private ZombieLocomotionContext ctx;
    private SubStateMachine subFsm;

    private IdleSubState idle;
    private WanderSubState wander;

    public string CurrentSubStateName => subFsm.Current != null ? subFsm.Current.Name : "None";

    public LocomotionState(ZombieLocomotionContext ctx)
    {
        this.ctx = ctx;

        subFsm = new SubStateMachine();

        // Create substates once (no GC churn)
        idle = new IdleSubState(ctx, this);
        wander = new WanderSubState(ctx, this);
    }

    public void Enter()
    {
        subFsm.ChangeState(idle);
    }

    public void Tick()
    {
        subFsm.Tick();
    }

    // Substates call these
    public void ToIdle() => subFsm.ChangeState(idle);
    public void ToWander() => subFsm.ChangeState(wander);
}
