using UnityEngine;
using UnityEngine.AI;

public class ZombieBrain : MonoBehaviour
{
    [Header("Locomotion Tuning")]
    [SerializeField] private float idleSeconds = 2f;
    [SerializeField] private float wanderRadius = 5f;
    [SerializeField] private float walkSpeed = 1.5f;

    [Header("Building Wander")]
    [Range(0f, 1f)]
    [SerializeField] private float chancePickOtherFloor = 0.20f;
    [SerializeField] private float wanderPointSnapRadius = 1.25f;

    [Header("Path Budget (Wander)")]
    [SerializeField] private float minSecondsBetweenPathRequests = 5.5f;
    [SerializeField] private int maxPathRequestsPerMinute = 6;

    [Header("Perception + Combat")]
    [SerializeField] private Transform playerTarget; // drag player here OR tag the player "Player"
    [SerializeField] private float activationDistance = 25f;
    [SerializeField] private float sightRange = 18f;
    [SerializeField] private float fovDegrees = 110f;
    [SerializeField] private LayerMask losBlockers;
    [SerializeField] private float attackRange = 1.6f;

    [Header("Optional")]
    [SerializeField] private Animator animator;
    [SerializeField] private bool debugGui;

    private ZombieLocomotionContext locoCtx;
    private ZombieAIContext aiCtx;
    private ZombieHFSM hfsm;

    private void Awake()
    {
        var agent = GetComponent<NavMeshAgent>();
        var tracker = GetComponent<ZombieLocationTracker>();

        locoCtx = new ZombieLocomotionContext
        {
            zombieTransform = transform,
            agent = agent,
            animator = animator != null ? animator : GetComponentInChildren<Animator>(),

            idleSeconds = idleSeconds,
            wanderRadius = wanderRadius,
            walkSpeed = walkSpeed,

            locationTracker = tracker,
            chancePickOtherFloor = chancePickOtherFloor,
            wanderPointSnapRadius = wanderPointSnapRadius,

            minSecondsBetweenPathRequests = minSecondsBetweenPathRequests,
            maxPathRequestsPerMinute = maxPathRequestsPerMinute
        };

        locoCtx.InitializePathBudget();

        // Auto-find player if not assigned
        if (playerTarget == null)
        {
            var playerGo = GameObject.FindGameObjectWithTag("Player");
            if (playerGo != null) playerTarget = playerGo.transform;
        }

        aiCtx = new ZombieAIContext
        {
            loco = locoCtx,
            target = playerTarget,

            activationDistance = activationDistance,
            sightRange = sightRange,
            fovDegrees = fovDegrees,
            losBlockers = losBlockers,

            attackRange = attackRange
        };

        hfsm = new ZombieHFSM(aiCtx);
        hfsm.Enter();
    }

    private void Update()
    {
        // Only force LOS checks when we are already engaged (Alerted/Aware).
        bool engaged = hfsm != null && (hfsm.CurrentRootStateName == "Alerted" || hfsm.CurrentRootStateName == "Aware");

        aiCtx.TickPerception(force: engaged);

        hfsm.Tick();
    }

    public void HearNoise(Vector3 origin)
    {
        if (aiCtx == null) return;
        aiCtx.RegisterNoiseStimulus(origin);
    }


#if UNITY_EDITOR
    private void OnGUI()
    {
        if (!debugGui || hfsm == null) return;

        GUI.Label(new Rect(10, 10, 800, 20), $"Root: {hfsm.CurrentRootStateName} | Leaf: {hfsm.CurrentLeafStateName}");
    }
#endif
}
