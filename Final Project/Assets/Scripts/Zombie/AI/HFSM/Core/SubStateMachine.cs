public class SubStateMachine
{
    public ISubState Current { get; private set; }

    public void ChangeState(ISubState next)
    {
        if (Current == next) return;

        Current?.Exit();
        Current = next;
        Current?.Enter();
    }

    public void Tick()
    {
        Current?.Tick();
    }
}

public interface ISubState
{
    void Enter();
    void Tick();
    void Exit();
    string Name { get; }
}
