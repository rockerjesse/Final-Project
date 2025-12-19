public class UnawareRootState : ISubState
{
    private ZombieAIContext ctx;
    private ZombieHFSM parent;

    private LocomotionState locomotion;

    public string Name => "Unaware";

    public UnawareRootState(ZombieAIContext ctx, ZombieHFSM parent)
    {
        this.ctx = ctx;
        this.parent = parent;

        locomotion = new LocomotionState(ctx.loco);
    }

    public void Enter()
    {
        locomotion.Enter();
    }

    public void Tick()
    {
        locomotion.Tick();

        // Anything that triggers attention goes to Alerted.
        if (ctx.ConsumeStimulus())
        {
            parent.ToAlerted();
            return;
        }
    }

    public void Exit() { }
}