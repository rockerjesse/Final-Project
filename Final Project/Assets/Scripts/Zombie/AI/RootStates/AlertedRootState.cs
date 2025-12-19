using UnityEngine;

public class AlertedRootState : ISubState, IHasSubStateName
{
    private ZombieAIContext ctx;
    private ZombieHFSM parent;

    private SubStateMachine subFsm;
    private InvestigateSubState investigate;

    private float confirmTimer;

    public string Name => "Alerted";
    public string CurrentSubStateName => subFsm.Current != null ? subFsm.Current.Name : "None";

    private float enterTime;

    private const float minAlertedSecondsForNoiseExit = 6f;
    private const float noiseExitUnobscuredRange = 10f;

    public AlertedRootState(ZombieAIContext ctx, ZombieHFSM parent)
    {
        this.ctx = ctx;
        this.parent = parent;

        subFsm = new SubStateMachine();
        investigate = new InvestigateSubState(ctx);
    }

    public void Enter()
    {
        enterTime = Time.time;
        confirmTimer = 0f;
        subFsm.ChangeState(investigate);
    }

    public void Tick()
    {
        // If we can see the target consistently for a moment, we “commit” to Aware.
        if (ctx.canSeeTarget)
        {
            confirmTimer += Time.deltaTime;
            if (confirmTimer >= ctx.confirmSeconds)
            {
                parent.ToAware();
                return;
            }
        }
        else
        {
            confirmTimer = 0f;
        }

        subFsm.Tick();

        bool recentlyStimulated = ctx.RecentlyStimulated(0.25f);

        bool isNoise = ctx.lastStimulusType == ZombieAIContext.StimulusType.Noise;

        if (isNoise)
        {
            bool timeOk = (Time.time - enterTime) >= minAlertedSecondsForNoiseExit;

            // Only for NOISE: don’t exit Alerted until we’re close to the investigate destination
            // AND have unobstructed LOS to it.
            bool clearedSpot = ctx.IsPointUnobscuredWithin(ctx.lastKnownTargetPos, noiseExitUnobscuredRange);

            if (!ctx.canSeeTarget && timeOk && clearedSpot && !recentlyStimulated)
            {
                parent.ToUnaware();
                return;
            }
        }
        else
        {
            // Normal behavior (ex: Aware -> Alerted because we lost LOS of player):
            // exit when investigate finishes.
            bool minTimeInAlerted = (Time.time - enterTime) > 0.15f;

            if (investigate.IsFinished && !ctx.canSeeTarget && minTimeInAlerted && !recentlyStimulated)
            {
                parent.ToUnaware();
                return;
            }
        }
    }

    public void Exit() { }
}
